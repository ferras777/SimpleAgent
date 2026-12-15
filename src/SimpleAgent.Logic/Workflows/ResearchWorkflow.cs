using System.Runtime.ExceptionServices;
using Microsoft.Agents.AI.Workflows;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Routes a bounded harness run through an evidence check and at most one read-only repair pass.</summary>
internal static class ResearchWorkflow
{
    internal static async Task<RunResult> ExecuteAsync(AgentTask task, RunContext run, int maxTurns,
        Func<CancellationToken, Task<RunResult>> gather, CancellationToken token)
    {
        var activity = System.Diagnostics.Activity.Current;
        bool repaired = false;
        RunResult? draft = null;
        ExceptionDispatchInfo? failure = null;
        Func<string, string> plan = _ => task.Attachment is null ? RESEARCH : DOCUMENT;
        Func<string, CancellationToken, ValueTask<string>> research = async (route, cancellation) =>
        {
            try
            {
                draft = await AgentTelemetry.MeasureAsync(GATHER, () => gather(cancellation));
                return route;
            }
            catch (Exception error)
            {
                failure = ExceptionDispatchInfo.Capture(error);
                throw;
            }
        };
        Func<string, string> review = route =>
        {
            bool supported = HasEvidence(task, draft!, route == DOCUMENT);
            if (supported)
            {
                return ACCEPT;
            }
            return !repaired && draft!.Turns + REPAIR_TURNS <= maxTurns ? REPAIR : REJECT;
        };
        Func<string, string> repair = _ =>
        {
            activity?.SetTag("agent.workflow.repaired", true);
            repaired = true;
            run.RepairEvidence();
            return plan(START);
        };
        Func<string, string> finish = verdict => verdict;

        // Only routing labels travel through workflow events. The task and results stay local to this run.
        var start = plan.BindAsExecutor(PLAN);
        var collect = research.BindAsExecutor(GATHER);
        var verify = review.BindAsExecutor(VERIFY);
        var retry = repair.BindAsExecutor(REPAIR);
        var publish = finish.BindAsExecutor(FINISH);
        var graph = new WorkflowBuilder(start)
            .AddEdge(start, collect)
            .AddEdge(collect, verify)
            .AddEdge<string>(verify, retry, verdict => verdict == REPAIR)
            .AddEdge(retry, collect)
            .AddEdge<string>(verify, publish, verdict => verdict != REPAIR)
            .WithOutputFrom(publish)
            .Build();
        try
        {
            await using var completed = await InProcessExecution.RunAsync(graph, START, cancellationToken: token);
            token.ThrowIfCancellationRequested();
            failure?.Throw();
            var error = completed.OutgoingEvents.OfType<WorkflowErrorEvent>().FirstOrDefault();
            if (error is not null)
            {
                throw new InvalidOperationException("The research workflow failed.", error.Exception);
            }
            var verdict = completed.OutgoingEvents.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data as string;
            activity?.SetTag("agent.workflow.verdict", verdict);
            if (verdict is not ACCEPT)
            {
                throw new InvalidDataException("The workflow could not establish evidence for the answer.");
            }
            return draft ?? throw new InvalidDataException("The workflow did not produce an answer.");
        }
        catch when (failure is not null)
        {
            failure.Throw();
            throw;
        }
    }

    private static bool HasEvidence(AgentTask task, RunResult draft, bool document)
    {
        if (!document && draft.Sources.Length > 0)
        {
            return true;
        }
        return draft.Executions.Any(item => IsEvidence(task, item, document));
    }

    internal static bool IsEvidence(AgentTask task, ToolExecution item, bool document) =>
        item.Error is null && !string.IsNullOrWhiteSpace(item.Output)
            && item.Call.Name is not (ToolNames.WRITE_REPORT or ToolNames.ASK_USER or ToolNames.SELECT_ATTACHMENT)
            && (!document || !task.ExternalTools.ContainsKey(item.Call.Name) && item.Call.Name is
                ToolNames.READ_FILE or ToolNames.ARCHIVE_OPEN or ToolNames.TRANSCRIBE_AUDIO or ToolNames.OCR_READ
                or ToolNames.INSPECT_IMAGE or ToolNames.DOCX_FIND or ToolNames.PDF_SEARCH or ToolNames.PDF_READ_PAGE
                or ToolNames.JSON_LIST or ToolNames.TABLE_READ or ToolNames.TABLE_QUERY or ToolNames.TABLE_COMPARE
                or ToolNames.TABLE_JOIN or ToolNames.DATA_QUERY or ToolNames.EVIDENCE_FIND);

    private const int REPAIR_TURNS = 2;
    private const string START = "start";
    private const string DOCUMENT = "document";
    private const string RESEARCH = "research";
    private const string PLAN = "plan";
    private const string GATHER = "gather";
    private const string VERIFY = "verify";
    private const string REPAIR = "repair";
    private const string ACCEPT = "accept";
    private const string REJECT = "reject";
    private const string FINISH = "finish";
}
