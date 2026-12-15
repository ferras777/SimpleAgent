using Microsoft.Extensions.AI;
using SimpleAgent.Models.Runs;

namespace SimpleAgent.Logic;

/// <summary>Specifies the review wire contract and validates provider output.</summary>
public interface IReviewFormat
{
    /// <summary>Gets the schema to request from the chat provider.</summary>
    ChatResponseFormat Format { get; }

    /// <summary>Checks a decision against only the evidence shown to the reviewer.</summary>
    /// <param name="text">Raw model output.</param>
    /// <param name="visible">Unescaped passages keyed by execution number.</param>
    /// <param name="task">The current task and requested display format.</param>
    ReviewDecision Read(string text, IReadOnlyDictionary<int, string> visible, AgentTask task);
}
