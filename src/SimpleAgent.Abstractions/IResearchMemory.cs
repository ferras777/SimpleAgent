namespace SimpleAgent.Abstractions;

/// <summary>Retrieves a bounded set of user-maintained notes for one research question.</summary>
public interface IResearchMemory
{
    /// <summary>Returns matching notes from the selected profile, or none when recall is disabled.</summary>
    /// <param name="question">The current user question.</param>
    IReadOnlyList<string> Recall(string question);

    /// <summary>Recalls relevant notes, optionally using the configured local embedding provider.</summary>
    /// <param name="question">The current user question.</param>
    /// <param name="token">Cancels recall before model inference.</param>
    Task<IReadOnlyList<string>> RecallAsync(string question, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(Recall(question));
    }
}
