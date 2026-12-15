namespace SimpleAgent.OpenAI;

/// <summary>Provides the model credentials and the deadline for each Responses API call.</summary>
public sealed class OpenAiOptions
{
    /// <summary>Gets or sets the session's bearer credential.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Gets the optional Chat Completions base URI. The default uses the Responses API.</summary>
    public Uri? ChatEndpoint { get; set; }

    /// <summary>Gets the dedicated credential for a compatible chat endpoint.</summary>
    public string? ChatApiKey { get; init; }

    /// <summary>Gets whether the chat endpoint can receive this model's requests.</summary>
    public bool IsValidChatEndpoint => ChatEndpoint is null || ChatEndpoint is { IsAbsoluteUri: true } uri
        && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0
        && uri.AbsolutePath.EndsWith(PATH_SEPARATOR) && !string.IsNullOrWhiteSpace(uri.Host)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)
        && (uri.IsLoopback || !string.IsNullOrWhiteSpace(ChatApiKey));

    /// <summary>Gets the requested model ID.</summary>
    public string Model { get; init; } = DEFAULT_MODEL;

    /// <summary>Gets the file transcription model ID.</summary>
    public string TranscriptionModel { get; init; } = "gpt-transcribe";

    /// <summary>Gets the request deadline in seconds.</summary>
    public int TimeoutSeconds { get; init; } = DEFAULT_TIMEOUT_SECONDS;

    /// <summary>The maximum permitted per-turn deadline.</summary>
    public const int MAX_TIMEOUT_SECONDS = 600;
    internal const string DEFAULT_MODEL = "gpt-5.4-mini";
    private const char PATH_SEPARATOR = '/';
    private const int DEFAULT_TIMEOUT_SECONDS = 120;
}
