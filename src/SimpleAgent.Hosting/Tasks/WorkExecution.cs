using System.Diagnostics;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Hosting;

/// <summary>Persists charges before more work can start and preserves concurrent stop requests.</summary>
internal sealed class WorkExecution : IRunObserver
{
    internal WorkExecution(IWorkStore store, WorkItem item, Action<WorkItem>? progress)
    {
        _store = store;
        Item = item;
        _elapsed = item.Elapsed;
        _progress = progress;
    }

    internal WorkItem Save(WorkItem next, bool boundary = false)
    {
        Item = _store.Change(Item.Name, saved =>
        {
            if (saved.State == WorkState.Cancelled)
            {
                return saved;
            }
            var state = saved.State == WorkState.Pausing && next.Active
                ? boundary ? WorkState.Paused : WorkState.Pausing : next.State;
            return next with { State = state, Elapsed = _elapsed + _watch.Elapsed };
        });
        _progress?.Invoke(Item);
        if (Item.State == WorkState.Cancelled)
        {
            throw new OperationCanceledException("The task was cancelled.");
        }
        return Item;
    }

    internal void BeginRequest()
    {
        if (Item.Requests >= Item.Limits.MaxRequests || Item.Tokens >= Item.Limits.MaxTokens)
        {
            throw new InvalidOperationException("The saved request or token budget is exhausted.");
        }
        Save(Item with { Requests = Item.Requests + 1 });
    }

    internal void Record(long? tokens, int searches)
    {
        if (tokens is null or < 0)
        {
            Save(Item with { Tokens = Item.Limits.MaxTokens });
            throw new InvalidDataException("The provider omitted usage required for task budgeting.");
        }
        Save(Item with { Tokens = checked(Item.Tokens + tokens.Value), Tools = checked(Item.Tools + searches) });
    }

    /// <inheritdoc/>
    public void ModelStarted(int turn) => BeginRequest();

    /// <inheritdoc/>
    public void ModelFinished(ModelTurn response) => Record(response.Tokens, response.SearchStatuses.Length);

    /// <inheritdoc/>
    public void ToolStarted(FunctionCall call)
    {
        if (Item.Tools >= Item.Limits.MaxTools)
        {
            throw new InvalidOperationException("The saved tool budget is exhausted.");
        }
        Save(Item with { Tools = Item.Tools + 1 });
    }

    /// <inheritdoc/>
    public void ToolFinished(ToolExecution result) { }

    internal WorkItem Item { get; private set; }
    private readonly IWorkStore _store;
    private readonly TimeSpan _elapsed;
    private readonly Stopwatch _watch = Stopwatch.StartNew();
    private readonly Action<WorkItem>? _progress;
}
