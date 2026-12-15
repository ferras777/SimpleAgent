namespace SimpleAgent.Hosting;

/// <summary>Selects an optional local research profile shared by the CLI and desktop hosts.</summary>
public sealed class MemoryOptions
{
    /// <summary>Gets or sets the profile name. Null disables memory access.</summary>
    public string? MemoryProfile { get; set; }

    internal string Root { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleAgent", "memory");

    internal bool IsValid => MemoryProfile is null || MemoryProfile.Length is > 0 and <= MAX_NAME_LENGTH
        && MemoryProfile.All(c => char.IsAsciiLetterOrDigit(c) || SEPARATORS.Contains(c));

    private const int MAX_NAME_LENGTH = 64;
    private const string SEPARATORS = "_-";
}
