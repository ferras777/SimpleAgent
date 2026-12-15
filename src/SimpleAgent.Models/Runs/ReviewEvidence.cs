namespace SimpleAgent.Models.Runs;

/// <summary>A literal passage in one of the outputs shown to a reviewer.</summary>
/// <param name="Id">One-based execution index in the worker's result.</param>
/// <param name="Quote">An exact excerpt of tool output.</param>
public sealed record ReviewEvidence(int Id, string Quote);
