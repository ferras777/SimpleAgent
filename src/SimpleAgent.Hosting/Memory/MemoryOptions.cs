namespace SimpleAgent.Hosting;

/// <summary>Selects an optional local research profile shared by the CLI and desktop hosts.</summary>
public sealed class MemoryOptions
{
    /// <summary>Gets or sets the profile name. Null disables memory access.</summary>
    public string? MemoryProfile { get; set; }

    internal string Root { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleAgent", "memory");

    /// <summary>Gets the optional OpenAI-compatible loopback base URI for embeddings.</summary>
    public Uri? MemoryEmbeddingEndpoint { get; init; }

    /// <summary>Gets the local model identifier paired with the embedding endpoint.</summary>
    public string? MemoryEmbeddingModel { get; init; }

    /// <summary>Gets the minimum cosine similarity for a semantic match.</summary>
    public float MemoryMinSimilarity { get; init; } = DEFAULT_SIMILARITY;

    /// <summary>Checks a profile name before any local data is accessed.</summary>
    /// <param name="name">User-selected profile identifier.</param>
    public static bool IsProfileName(string? name) => name is { Length: > 0 and <= MAX_NAME_LENGTH }
        && name.All(c => char.IsAsciiLetterOrDigit(c) || SEPARATORS.Contains(c));

    internal bool IsValid => (MemoryProfile is null || IsProfileName(MemoryProfile))
        && MemoryMinSimilarity is > 0 and <= 1
        && (MemoryEmbeddingEndpoint is null ? MemoryEmbeddingModel is null
            : !string.IsNullOrWhiteSpace(MemoryEmbeddingModel) && MemoryEmbeddingEndpoint.IsAbsoluteUri
                && MemoryEmbeddingEndpoint.Scheme is "http" or "https" && MemoryEmbeddingEndpoint.IsLoopback
                && MemoryEmbeddingEndpoint.UserInfo.Length == 0 && MemoryEmbeddingEndpoint.Query.Length == 0
                && MemoryEmbeddingEndpoint.Fragment.Length == 0
                && MemoryEmbeddingEndpoint.AbsolutePath.EndsWith(PATH_SEPARATOR));

    /// <summary>Maximum note length in UTF-16 code units.</summary>
    public const int MAX_TEXT_LENGTH = 512;
    private const char PATH_SEPARATOR = '/';
    private const float DEFAULT_SIMILARITY = 0.65f;
    private const int MAX_NAME_LENGTH = 64;
    private const string SEPARATORS = "_-";
}
