using SimpleAgent.Mcp;

namespace SimpleAgent.Hosting;

/// <summary>Separates the task allowlist from the chat and ordinary research connections.</summary>
internal sealed class WorkConnections
{
    internal McpOptions? Settings { get; set; }
}
