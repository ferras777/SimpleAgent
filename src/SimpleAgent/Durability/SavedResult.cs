namespace SimpleAgent.Durability;

/// <summary>Stores a tool receipt without granting future permission to the tool.</summary>
/// <param name="Output">The text submitted to the next provider turn.</param>
/// <param name="Error">The tool failure, if any.</param>
/// <param name="Denied">Whether review ended in refusal.</param>
internal sealed record SavedResult(string Output, string? Error, bool Denied);
