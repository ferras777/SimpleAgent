namespace SimpleAgent.OpenAI;

/// <summary>Holds Responses-specific research controls that have no portable chat equivalent.</summary>
/// <param name="ExternalNames">MCP declarations whose schemas may be non-strict.</param>
/// <param name="SearchLimit">Maximum hosted calls for a search turn.</param>
/// <param name="Effort">Optional provider reasoning effort.</param>
internal sealed record ResearchSettings(IReadOnlySet<string> ExternalNames, int? SearchLimit, string? Effort)
{
    internal const string KEY = "SimpleAgent.Research";
}
