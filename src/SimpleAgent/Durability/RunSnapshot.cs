namespace SimpleAgent.Durability;

/// <summary>Represents a versioned task checkpoint and any unresolved external operation.</summary>
/// <param name="Version">The storage format revision.</param>
/// <param name="Fingerprint">The digest of the task, provider, tools and policy settings.</param>
internal sealed record RunSnapshot(int Version, string Fingerprint)
{
    public List<SavedTurn> Turns { get; init; } = [];
    public string? PendingEffect { get; set; }
    public string? ReportHash { get; set; }
}
