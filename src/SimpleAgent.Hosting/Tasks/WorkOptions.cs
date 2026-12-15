namespace SimpleAgent.Hosting;

/// <summary>Limits shared across planning, all steps and retries of a saved task.</summary>
public sealed class WorkOptions
{
    /// <summary>Gets the maximum number of model requests started across all steps.</summary>
    public int MaxRequests { get; init; } = DEFAULT_REQUESTS;
    /// <summary>Gets the cumulative reported token limit checked before another request.</summary>
    public long MaxTokens { get; init; } = DEFAULT_TOKENS;
    /// <summary>Gets the combined hosted and local tool allowance.</summary>
    public int MaxTools { get; init; } = DEFAULT_TOOLS;
    /// <summary>Gets the maximum active execution time across attempts.</summary>
    public int MaxMinutes { get; init; } = DEFAULT_MINUTES;

    internal string Root { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleAgent", "tasks");
    internal bool IsValid => MaxRequests > 0 && MaxTokens > 0 && MaxTools > 0 && MaxMinutes is > 0 and <= DAY_MINUTES;
    private const int DEFAULT_REQUESTS = 24;
    private const int DEFAULT_TOKENS = 100_000;
    private const int DEFAULT_TOOLS = 48;
    private const int DEFAULT_MINUTES = 20;
    private const int DAY_MINUTES = 24 * 60;
}
