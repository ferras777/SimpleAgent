namespace SimpleAgent.Hosting;

/// <summary>Untrusted assertion from the structured response.</summary>
/// <param name="Claim">Claim text.</param>
/// <param name="Source">Tool name or prior reference.</param>
/// <param name="Quote">Verbatim tool excerpt.</param>
internal sealed record WorkAssertion(string Claim, string Source, string Quote);
