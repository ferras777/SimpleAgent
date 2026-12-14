using System.Text.Json.Serialization;

namespace SimpleAgent.Mcp;

/// <summary>Defines the external tool servers selected for a live run.</summary>
public sealed class McpOptions
{
    /// <summary>Gets or sets the configured endpoints by alias.</summary>
    [JsonPropertyName("mcpServers")]
    public Dictionary<string, McpServerOptions?>? Servers { get; set; }
}
