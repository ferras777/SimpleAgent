namespace SimpleAgent.Mcp;

/// <summary>Describes one stdio process or Streamable HTTP endpoint and its permitted tools.</summary>
public sealed record McpServerOptions
{
    /// <summary>The stdio executable.</summary>
    public string? Command { get; init; }
    /// <summary>The argument list for the stdio process.</summary>
    public string?[]? Args { get; init; }
    /// <summary>Environment overrides for the stdio process.</summary>
    public Dictionary<string, string?>? Env { get; init; }
    /// <summary>The HTTP endpoint.</summary>
    public Uri? Url { get; init; }
    /// <summary>Additional request headers.</summary>
    public Dictionary<string, string?>? Headers { get; init; }
    /// <summary>The permitted tool names.</summary>
    public string?[]? Tools { get; init; }
    /// <summary>Require confirmation even for tools that the server marks as read-only.</summary>
    public bool RequireApproval { get; init; }

    /// <summary>Whether the endpoint and transport settings agree.</summary>
    public bool IsValid => (Tools is null || Tools.All(name => !string.IsNullOrWhiteSpace(name)))
        && (Url is null
            ? !string.IsNullOrWhiteSpace(Command) && Headers is null
                && (Args is null || Args.All(arg => arg is not null))
                && (Env is null || Env.All(entry => !string.IsNullOrWhiteSpace(entry.Key) && entry.Value is not null))
            : Command is null && Args is null && Env is null && IsSupportedEndpoint(Url)
                && (Headers is null || Headers.All(entry => !string.IsNullOrWhiteSpace(entry.Key)
                    && entry.Value is not null && !entry.Value.Any(char.IsControl))));

    private static bool IsSupportedEndpoint(Uri uri) => uri.IsAbsoluteUri && uri.UserInfo.Length == 0
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback);
}
