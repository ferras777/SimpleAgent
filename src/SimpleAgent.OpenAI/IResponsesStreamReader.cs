using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

/// <summary>Consumes provider events until the terminal response.</summary>
internal interface IResponsesStreamReader
{
    /// <summary>Reads one stream in order.</summary>
    /// <param name="stream">The response stream.</param>
    /// <param name="token">The linked request deadline.</param>
    Task<ModelTurn> ReadStreamAsync(Stream stream, CancellationToken token);
}
