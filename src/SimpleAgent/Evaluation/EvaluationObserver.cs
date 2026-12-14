using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Evaluation;

/// <summary>Collects per-task usage and tool outcomes while forwarding lifecycle events to the console.</summary>
internal sealed class EvaluationObserver : IEvaluationObserver
{
    internal EvaluationObserver(IRunObserver timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        _timeline = timeline;
    }

    /// <inheritdoc/>
    public void BeginTask()
    {
        StartedTurns = 0;
        _usage = new RunUsage();
        _calls.Clear();
    }

    /// <inheritdoc/>
    public void ModelStarted(int turn)
    {
        StartedTurns = turn;
        _timeline.ModelStarted(turn);
    }

    /// <inheritdoc/>
    public void ModelFinished(ModelTurn response)
    {
        _usage.Include(response.Tokens);
        foreach (string status in response.SearchStatuses)
        {
            _calls.Add(new(StartedTurns, ToolNames.WEB, "hosted", status, null));
        }

        _timeline.ModelFinished(response);
    }

    /// <inheritdoc/>
    public void ToolStarted(FunctionCall call)
    {
        _calls.Add(new(StartedTurns, call.Name, "local", "started", null));
        _timeline.ToolStarted(call);
    }

    /// <inheritdoc/>
    public void ToolFinished(ToolExecution result)
    {
        _calls[^1] = _calls[^1] with { Status = result.Error is null ? "completed" : "failed", Error = result.Error };
        _timeline.ToolFinished(result);
    }

    /// <inheritdoc/>
    public void CheckpointObserved(TaskCheckpoint checkpoint, int remainingTurns) =>
        _timeline.CheckpointObserved(checkpoint, remainingTurns);

    public int StartedTurns { get; private set; }
    public int CompletedTurns => _usage.Turns;
    public long? Tokens => StartedTurns == CompletedTurns ? _usage.Tokens : null;
    public IReadOnlyList<ToolAttempt> Calls => _calls;

    private readonly IRunObserver _timeline;
    private readonly List<ToolAttempt> _calls = [];
    private RunUsage _usage = new();
}
