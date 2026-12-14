namespace SealBot;

/// <summary>Describes a connected server and the tools permitted for this session.</summary>
/// <param name="Name">The configured server name.</param>
/// <param name="Tools">The tool names formatted for the connections pane.</param>
internal sealed record ServerInfo(string Name, string Tools);
