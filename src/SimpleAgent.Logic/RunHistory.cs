using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Logic;

/// <summary>Tracks the append-only turn sequence and evidence still needed to finish one task.</summary>
internal sealed class RunHistory
{
    internal int Count => _steps.Count;

    internal ToolContinuation? Last => _steps.LastOrDefault();

    internal void Append(ModelTurn response, IEnumerable<ToolExecution> outputs) =>
        _steps.Add(new ToolContinuation(response, outputs));

    // The prompt counts distinct requirements. Completion checks every document for each requirement.
    internal int PendingChecks => _unresolved.Keys.Select(key => key.Requirement).Distinct().Count();

    internal bool TryRecover(ModelTurn response, AgentTask task)
    {
        if (_unresolved.Count > 0 && task.ReportPrefix is not null && !string.IsNullOrWhiteSpace(response.Answer))
        {
            var draft = new RunResult(response, _steps);
            if (_unresolved.Values.All(miss => draft.ConfirmsRecordAfterMiss(task, miss))
                && ReportEvidence.Issue(task, draft) is null)
            {
                _unresolved.Clear();
            }
        }
        if (task.RemainingTurns is not > RESERVED_TURNS)
        {
            return false;
        }

        if (!_retriedCheckpoints && PendingChecks > 0 && !string.IsNullOrWhiteSpace(response.Answer))
        {
            _steps.Add(ToolContinuation.RetryCheckpoints(response));
            _retriedCheckpoints = true;
            return true;
        }

        if (!_retriedSearch && response.AllSearchesFailed && string.IsNullOrWhiteSpace(response.Answer)
            && task.OffersBuiltInTool(ToolNames.WEB))
        {
            _steps.Add(ToolContinuation.RetrySearch(response));
            _retriedSearch = true;
            return true;
        }

        return false;
    }

    internal void Observe(TaskCheckpoint check, string? document)
    {
        var key = (check.Requirement.ToUpperInvariant(), check.Marker is null ? null : document);
        if (check.Verified)
        {
            _unresolved.Remove(key);
        }
        else
        {
            _unresolved[key] = check;
        }
    }

    internal void RequestEvidence(string? check)
    {
        _steps.Add(ToolContinuation.RetryEvidence(_final
            ?? throw new InvalidOperationException("No answer to review."), check));
    }

    internal RunResult Complete(ModelTurn response)
    {
        if (_unresolved.Count != 0)
        {
            var error = new InvalidDataException("Unresolved task checkpoints: " +
                string.Join(", ", _unresolved.Values.Select(check => check.Requirement)));
            error.Data[typeof(TaskCheckpoint)] = _unresolved.Count;
            throw error;
        }

        if (string.IsNullOrWhiteSpace(response.Answer))
        {
            throw new InvalidDataException("Web search failed and the model returned no answer.");
        }

        _final = response;
        return new RunResult(response, _steps);
    }

    private const int RESERVED_TURNS = 2; // The current request and the final answer.
    private readonly List<ToolContinuation> _steps = [];
    private readonly Dictionary<(string Requirement, string? Document), TaskCheckpoint> _unresolved = [];
    private ModelTurn? _final;
    private bool _retriedSearch;
    private bool _retriedCheckpoints;
}
