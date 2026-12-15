using SimpleAgent.Models.Runs;

namespace SimpleAgent.Abstractions;

/// <summary>Executes one independent task with the caller's optional tool and clarification channels.</summary>
public interface IAgentRunner
{
    /// <summary>Runs a task with its connected tools and optional user clarification channel.</summary>
    /// <param name="task">The user's question and available tools.</param>
    /// <param name="token">Cancels model, tool and user exchanges.</param>
    /// <param name="externalTools">The connected session for the task's external tools.</param>
    /// <param name="clarification">The channel for a user reply when a question blocks progress.</param>
    Task<RunResult> RunAsync(AgentTask task, CancellationToken token, IExternalTools? externalTools = null,
        IUserClarification? clarification = null);
}
