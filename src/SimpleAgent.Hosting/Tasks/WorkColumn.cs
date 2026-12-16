namespace SimpleAgent.Hosting;

/// <summary>One bounded column hint without a sample value.</summary>
/// <param name="Position">One-based column index.</param>
/// <param name="Header">Recognized or explicitly requested header, if available.</param>
/// <param name="Type">Shape inferred from the sampled populated cells.</param>
internal sealed record WorkColumn(int Position, string? Header, string Type);
