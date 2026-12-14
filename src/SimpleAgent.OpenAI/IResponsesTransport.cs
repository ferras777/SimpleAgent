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

/// <summary>Sends one Responses payload under a single deadline.</summary>
internal interface IResponsesTransport
{
    /// <summary>Returns the completed turn after the provider stream has finished.</summary>
    /// <param name="payload">The encoded request fields.</param>
    /// <param name="token">Cancels request and stream processing.</param>
    Task<ModelTurn> SendAsync(Dictionary<string, object> payload, CancellationToken token);
}
