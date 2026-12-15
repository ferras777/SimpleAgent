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

    /// <summary>Regenerates only pending steps and pauses for human review.</summary>
    /// <param name="name">Name of a paused or failed task.</param>
    /// <param name="progress">Receives committed snapshots.</param>
    /// <param name="token">Cancels the planner request.</param>
    Task<WorkItem> ReplanAsync(string name, Action<WorkItem>? progress, CancellationToken token);

    /// <summary>Continues a paused or interrupted task, or explicitly retries a failed attempt.</summary>
    /// <param name="name">Saved task name.</param>
    /// <param name="retry">Require a failed task instead of a paused task.</param>
    /// <param name="progress">Receives committed snapshots.</param>
    /// <param name="token">Pauses execution on cancellation.</param>
    Task<WorkItem> ContinueAsync(string name, bool retry, Action<WorkItem>? progress,
        CancellationToken token);
}
