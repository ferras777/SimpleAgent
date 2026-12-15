using System.Collections.Immutable;

namespace SimpleAgent.Models.Runs;

/// <summary>The checked result of an independent review.</summary>
/// <param name="Verdict">The accepted decision or local rejection.</param>
/// <param name="Correction">Replacement text for a correction only.</param>
/// <param name="Reason">A concise statement of the issue or supporting fact.</param>
/// <param name="Evidence">Passages verified against the handoff.</param>
public sealed record ReviewDecision(ReviewVerdict Verdict, string? Correction, string Reason,
    ImmutableArray<ReviewEvidence> Evidence)
{
    /// <summary>Gets the local rejection category when validation discarded a response.</summary>
    public ReviewRejection? Rejection { get; init; }
}
