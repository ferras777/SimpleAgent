namespace SimpleAgent.Hosting;

/// <summary>A bounded observation from a successful tool or a provider citation.</summary>
/// <param name="Id">Stable reference within this task.</param>
/// <param name="Tool">Observed operation.</param>
/// <param name="Origin">Document, citation or operation label.</param>
/// <param name="Excerpt">Literal tool output or provider title.</param>
/// <param name="Detail">Executed equation or bounded arguments for inspection.</param>
/// <param name="Document">Whether the operation read a selected document.</param>
public sealed record WorkSource(string Id, string Tool, string Origin, string Excerpt, string Detail,
    bool Document = false);
