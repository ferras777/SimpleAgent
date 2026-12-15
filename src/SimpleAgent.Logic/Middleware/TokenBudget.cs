namespace SimpleAgent.Logic;

/// <summary>Stops follow-up work when a configured cumulative usage allowance runs out.</summary>
/// <param name="limit">The allowed reported token total, or null for unlimited runs.</param>
internal sealed class TokenBudget(long? limit)
{
    internal void Record(long? tokens)
    {
        if (_remaining is not null)
        {
            _remaining -= tokens ?? throw new InvalidOperationException("The provider omitted required token usage.");
        }
    }

    internal bool HasCapacity => _remaining is null or > 0;

    internal void RequireCapacity()
    {
        if (!HasCapacity)
        {
            throw new InvalidOperationException("The task token budget was exhausted.");
        }
    }

    private long? _remaining = limit;
}
