namespace SimpleAgent.Hosting;

/// <summary>A model assertion with a locally matched quotation when available.</summary>
/// <param name="Claim">Statement in the step answer.</param>
/// <param name="Quote">Text supplied for comparison with the observed output.</param>
/// <param name="SourceId">Resolved observation identifier, absent for unmatched assertions.</param>
public sealed record WorkClaim(string Claim, string Quote, string? SourceId);
