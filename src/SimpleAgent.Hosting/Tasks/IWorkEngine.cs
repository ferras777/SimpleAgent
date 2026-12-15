using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using SimpleAgent.Abstractions;
using SimpleAgent.Logic;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.OpenAI;

namespace SimpleAgent.Hosting;

/// <summary>Runs a saved research plan with a fresh harness session for each pending step.</summary>
public interface IWorkEngine
{
    /// <summary>Creates a new task, optionally pausing for review immediately after planning.</summary>
    /// <param name="name">Unique task name.</param>
    /// <param name="goal">User instructions.</param>
    /// <param name="files">Selected local inputs.</param>
    /// <param name="web">Whether to permit web tools subject to host policy.</param>
    /// <param name="planOnly">Pause after producing the plan.</param>
    /// <param name="progress">Receives committed snapshots.</param>
    /// <param name="token">Pauses execution on cancellation.</param>
    Task<WorkItem> StartAsync(string name, string goal, string[] files, bool web, bool planOnly,
        Action<WorkItem>? progress, CancellationToken token);

    /// <summary>Continues a paused or interrupted task, or explicitly retries a failed attempt.</summary>
    /// <param name="name">Saved task name.</param>
    /// <param name="retry">Require a failed task instead of a paused task.</param>
    /// <param name="progress">Receives committed snapshots.</param>
    /// <param name="token">Pauses execution on cancellation.</param>
    Task<WorkItem> ContinueAsync(string name, bool retry, Action<WorkItem>? progress,
        CancellationToken token);
}
