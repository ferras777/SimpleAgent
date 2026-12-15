namespace SimpleAgent.Durability;

/// <summary>Describes a single opt-in checkpoint within the current user's local application data.</summary>
internal sealed class JournalOptions
{
    internal string Name { get; set; } = string.Empty;
    internal bool Resume { get; set; }
    internal int? PauseAfter { get; set; }
    internal string? Report { get; set; }
    internal bool Clarify { get; set; }
    internal string? McpConfig { get; set; }
    internal string Root { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleAgent", "runs");

    internal bool IsValid => Name.Length is > 0 and <= MAX_NAME_LENGTH
        && Name.All(c => char.IsAsciiLetterOrDigit(c) || SEPARATORS.Contains(c))
        && Path.IsPathFullyQualified(Root);

    private const int MAX_NAME_LENGTH = 64;
    private const string SEPARATORS = "_-";
}
