using SimpleAgent.Models.Turns;

namespace SimpleAgent.Abstractions;

/// <summary>Obtains a user's decision about a single pending operation.</summary>
public interface IToolApproval
{
    /// <summary>Asks for explicit permission to execute this exact call once.</summary>
    /// <param name="call">The original call, including its arguments.</param>
    /// <param name="token">Cancels the pending decision.</param>
    Task<bool> ApproveAsync(FunctionCall call, CancellationToken token);
}
