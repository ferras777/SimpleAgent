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

/// <summary>Owns a set of discovered external tools and their live connections.</summary>
public interface IMcpSession : IExternalTools, IAsyncDisposable
{
    /// <summary>Gets the permitted tool names for each server.</summary>
    IReadOnlyDictionary<string, string[]> ConnectedServers { get; }
}
