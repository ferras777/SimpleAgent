using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Mcp;

/// <summary>Routes a model-facing function name to the original MCP client and tool.</summary>
/// <param name="Client">The connection that discovered the tool.</param>
/// <param name="Name">The exact name expected by the server.</param>
internal sealed record ConnectedTool(McpClient Client, string Name);
