using SimpleAgent.Models.Runs;

namespace SimpleAgent.Hosting;

/// <summary>Wire values before validation of verdicts and quoted tool receipts.</summary>
/// <param name="Verdict">Case-sensitive schema value.</param>
/// <param name="Correction">A replacement or explicit null.</param>
/// <param name="Reason">Short explanation of the decision.</param>
/// <param name="Evidence">Passages to verify against visible outputs.</param>
internal sealed record ReviewPayload(string Verdict, string? Correction, string Reason, ReviewEvidence[] Evidence);
