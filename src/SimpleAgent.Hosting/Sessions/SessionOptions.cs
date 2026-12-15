namespace SimpleAgent.Hosting;

/// <summary>Names an optional provider conversation in the current user's profile.</summary>
public sealed class SessionOptions
{
    /// <summary>Gets or sets the opt-in conversation name. A null name disables storage.</summary>
    public string? SessionName { get; set; }

    internal bool IsValid => SessionName is null || SessionName.Length is > 0 and <= MAX_NAME_LENGTH
        && SessionName.All(c => char.IsAsciiLetterOrDigit(c) || SEPARATORS.Contains(c));

    internal string DirectoryPath { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleAgent", "sessions");

    private const int MAX_NAME_LENGTH = 64;
    private const string SEPARATORS = "-_";
}
