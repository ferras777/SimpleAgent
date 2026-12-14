using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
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
        : this(http, options, trace, TimeProvider.System) { }

    /// <summary>Creates a streaming client for a single run.</summary>
    /// <param name="http">The session's HTTP transport.</param>
    /// <param name="options">The validated credentials, model and deadline.</param>
    /// <param name="trace">The sink for visible protocol events.</param>
    /// <param name="timeProvider">The clock supplying the local date for each chat request.</param>
    public ResponsesClient(HttpClient http, IOptions<OpenAiOptions> options, IResponseProgress trace,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
        _options = options.Value;
        _trace = trace;
        _transport = CreateTransport(http, structuredAnswer: false);
        _evaluation = CreateTransport(http, structuredAnswer: true);
    }

    /// <inheritdoc/>
    public Task<ModelTurn> SendAsync(AgentTask task, ToolContinuation? continuation, CancellationToken token)
    {
        var (request, structured) = ResponsesRequestBuilder.Build(task, continuation, _options, _trace, _timeProvider);
        return (structured ? _evaluation : _transport).SendAsync(request, token);
    }

    private ResponsesTransport CreateTransport(HttpClient http, bool structuredAnswer)
    {
        var reader = new ResponsesStreamReader(_trace, new ResponseParser(structuredAnswer));
        return new ResponsesTransport(http, _options, _trace, reader);
    }

    private readonly TimeProvider _timeProvider;
    private readonly IResponsesTransport _transport;
    private readonly IResponsesTransport _evaluation;
    private readonly OpenAiOptions _options;
    private readonly IResponseProgress _trace;
}
