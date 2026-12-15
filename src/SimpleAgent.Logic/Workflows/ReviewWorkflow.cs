using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Allows one read-only repair and recheck when an independent decision lacks evidence.</summary>
internal static class ReviewWorkflow
{
    internal static async Task<RunResult> ExecuteAsync(AgentTask task, RunContext run, IReviewAgent reviewer,
        RunResult draft, Func<CancellationToken, Task<RunResult>> gather, CancellationToken token)
    {
        var first = await run.ReviewAsync(reviewer, draft, token);
        if (first.Review?.Verdict != ReviewVerdict.Uncertain || !run.TryRepairAfterReview(draft))
        {
            return draft.WithReview(first);
        }

        System.Diagnostics.Activity.Current?.SetTag("agent.review.repaired", true);
        var revised = await gather(token);
        token.ThrowIfCancellationRequested();
        var final = run.CanReview && HasNewEvidence(task, draft, revised)
            ? await run.ReviewAsync(reviewer, revised, token, draft.Answer) : null;
        return revised.WithRecheck(draft, first, final);
    }

    private static bool HasNewEvidence(AgentTask task, RunResult draft, RunResult revised)
    {
        bool document = task.Attachment is not null;
        if (!document && revised.Sources.ExceptBy(draft.Sources.Select(x => x.Url), x => x.Url).Any())
        {
            return true;
        }

        var known = draft.Executions.Where(item => item.Error is null).Select(Key).ToHashSet();
        return revised.Executions.Skip(draft.Executions.Length)
            .Any(item => ResearchWorkflow.IsEvidence(task, item, document) && !known.Contains(Key(item)));

        static (string Name, string Arguments, string Output) Key(ToolExecution item) =>
            (item.Call.Name, item.Call.Arguments, item.Output);
    }
}
