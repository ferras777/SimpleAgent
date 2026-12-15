namespace SimpleAgent.Models.Tools;

/// <summary>Describes a function offered by an external tool session.</summary>
/// <param name="Name">The model-facing function name.</param>
/// <param name="Description">The tool's purpose and expected usage.</param>
/// <param name="InputSchema">The JSON schema for the function arguments.</param>
public sealed record ExternalToolDefinition(string Name, string Description, string InputSchema)
{
    /// <summary>Gets the server and original operation names for approval previews.</summary>
    public string? Origin { get; init; }
    /// <summary>Gets whether tasks must exclude this destructive operation.</summary>
    public bool Destructive { get; init; }
    /// <summary>Whether each invocation needs a fresh user decision.</summary>
    public bool RequiresApproval { get; init; }
}
