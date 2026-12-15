namespace SealBot;

/// <summary>Accepts progress and clarification requests from an active session.</summary>
internal interface IChatFeedback
{
    /// <summary>Records a step in the current run.</summary>
    /// <param name="label">The step title.</param>
    /// <param name="summary">Optional short description.</param>
    /// <param name="trace">Complete diagnostic text.</param>
    void Report(string label, string? summary, string trace);

    /// <summary>Waits for the user's answer to a single question.</summary>
    /// <param name="question">The requested clarification.</param>
    /// <param name="token">Cancels the pending reply.</param>
    Task<string> AskAsync(string question, CancellationToken token);
}
