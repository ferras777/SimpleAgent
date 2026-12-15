using Microsoft.Agents.AI;

namespace SimpleAgent.Logic;

/// <summary>Restores and checkpoints a named local harness conversation.</summary>
public interface IAgentSessionStore
{
    /// <summary>Restores the last completed state or creates a new session.</summary>
    /// <param name="agent">The agent that owns the session format.</param>
    /// <param name="token">Cancels loading or initialization.</param>
    ValueTask<AgentSession> OpenAsync(AIAgent agent, CancellationToken token);

    /// <summary>Atomically saves a completed run.</summary>
    /// <param name="agent">The agent that owns the session format.</param>
    /// <param name="session">The completed conversation and context provider state.</param>
    /// <param name="token">Cancels serialization before commit.</param>
    ValueTask SaveAsync(AIAgent agent, AgentSession session, CancellationToken token);
}
