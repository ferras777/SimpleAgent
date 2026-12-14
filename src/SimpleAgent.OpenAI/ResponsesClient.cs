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

/// <summary>Streams one Responses API request through to its terminal event.</summary>
public sealed class ResponsesClient : IModelClient
{
    /// <summary>Creates a streaming client for a single run.</summary>
    /// <param name="http">The session's HTTP transport.</param>
    /// <param name="options">The validated credentials, model and deadline.</param>
    /// <param name="trace">The sink for visible protocol events.</param>
    public ResponsesClient(HttpClient http, IOptions<OpenAiOptions> options, IResponseProgress trace)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(trace);
        _options = options.Value;
        _trace = trace;
        var reader = new ResponsesStreamReader(trace, new ResponseParser());
        _transport = new ResponsesTransport(http, _options, trace, reader);
    }

    /// <inheritdoc/>
    public Task<ModelTurn> SendAsync(AgentTask task, ToolContinuation? continuation, CancellationToken token)
    {
        var request = ResponsesRequestBuilder.Build(task, continuation, _options, _trace);
        return _transport.SendAsync(request, token);
    }

    private readonly IResponsesTransport _transport;
    private readonly OpenAiOptions _options;
    private readonly IResponseProgress _trace;
}
