using SimpleAgent.Abstractions;

namespace SimpleAgent.Mcp;

/// <summary>Owns a set of discovered external tools and their live connections.</summary>
public interface IMcpSession : IExternalTools, IAsyncDisposable
{
    /// <summary>Gets the permitted tool names for each server.</summary>
    IReadOnlyDictionary<string, string[]> ConnectedServers { get; }
}
