using System.Collections.Immutable;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Models.Turns;

/// <summary>Continues a response with its local tool results or requests a bounded recovery turn.</summary>
public sealed class ToolContinuation
{
    /// <summary>Requires one result for every pending call in the response.</summary>
    /// <param name="turn">The model turn awaiting results.</param>
    /// <param name="outputs">The completed local calls.</param>
    public ToolContinuation(ModelTurn turn, IEnumerable<ToolExecution> outputs)
    {
        ArgumentNullException.ThrowIfNull(turn);
        ArgumentNullException.ThrowIfNull(outputs);
        Outputs = [.. outputs];
        var pending = turn.Calls.ToHashSet();
        if (pending.Count == 0 || Outputs.Length != pending.Count
            || Outputs.Any(result => result is null || !pending.Remove(result.Call)))
        {
            throw new ArgumentException("Supply exactly one result per pending tool call.", nameof(outputs));
        }

        Origin = turn;
    }

    private ToolContinuation(ModelTurn turn)
    {
        Origin = turn;
        Outputs = [];
    }

    /// <summary>Continues a failed hosted search response with no pending local calls.</summary>
    /// <param name="turn">The model turn whose hosted searches failed.</param>
    public static ToolContinuation RetrySearch(ModelTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (!turn.Calls.IsEmpty || !turn.AllSearchesFailed)
        {
            throw new ArgumentException("Expected failed hosted searches with no pending local calls.", nameof(turn));
        }

        return new ToolContinuation(turn);
    }

    /// <summary>Requests evidence after a completed research draft failed the workflow check.</summary>
    /// <param name="turn">The unsupported answer that the workflow rejected.</param>
    public static ToolContinuation RetryEvidence(ModelTurn turn) => RetryEvidence(turn, null);

    /// <summary>Requests a correction for a specific local validation failure.</summary>
    /// <param name="turn">The rejected model response.</param>
    /// <param name="check">Stable check code, or null for a general review.</param>
    public static ToolContinuation RetryEvidence(ModelTurn turn, string? check)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (!turn.Calls.IsEmpty || string.IsNullOrWhiteSpace(turn.Answer))
        {
            throw new ArgumentException("Expected a complete draft.", nameof(turn));
        }
        return new ToolContinuation(turn) { IsEvidenceRetry = true, FailedCheck = check };
    }

    /// <summary>Gets the failed local check when the host identified one.</summary>
    public string? FailedCheck { get; private init; }

    /// <summary>Gets whether the workflow requested a read-only evidence repair.</summary>
    public bool IsEvidenceRetry { get; private init; }

    /// <summary>Resumes a premature answer so the model can repair outstanding evidence checks.</summary>
    /// <param name="turn">The answer rejected by the run's checkpoint policy.</param>
    public static ToolContinuation RetryCheckpoints(ModelTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (!turn.Calls.IsEmpty || string.IsNullOrWhiteSpace(turn.Answer))
        {
            throw new ArgumentException("Expected an answer without pending calls.", nameof(turn));
        }

        return new ToolContinuation(turn) { IsCheckpointRetry = true };
    }

    /// <summary>Gets the model turn being continued.</summary>
    public ModelTurn Origin { get; }
    /// <summary>Gets the correlated tool outputs.</summary>
    public ImmutableArray<ToolExecution> Outputs { get; }
    /// <summary>Gets whether the continuation requests another hosted search.</summary>
    public bool IsSearchRetry => Outputs.IsEmpty && !IsCheckpointRetry && !IsEvidenceRetry;
    /// <summary>Gets whether the continuation requests a correction to an unverified answer.</summary>
    public bool IsCheckpointRetry { get; private init; }
}
