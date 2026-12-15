using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using Microsoft.Extensions.AI;
using OpenAI.Responses;
using Provider = OpenAI.Responses.ResponsesClient;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

// Responses is marked experimental by the OpenAI SDK used by Microsoft.Extensions.AI.OpenAI 10.11.
#pragma warning disable OPENAI001
/// <summary>Streams one Responses API request through to its terminal event.</summary>
public sealed class ResponsesClient : IModelClient
{
    /// <summary>Creates a streaming client for a single run.</summary>
    /// <param name="http">The session's HTTP transport.</param>
    /// <param name="options">The validated credentials, model and deadline.</param>
    /// <param name="trace">The sink for visible protocol events.</param>
    public ResponsesClient(HttpClient http, IOptions<OpenAiOptions> options, IResponseProgress trace)
        : this(http, options, trace, TimeProvider.System) { }

    /// <summary>Creates a streaming client with a host-provided clock.</summary>
    /// <param name="http">The session's HTTP transport.</param>
    /// <param name="options">The validated credentials, model and deadline.</param>
    /// <param name="trace">The sink for visible protocol events.</param>
    /// <param name="timeProvider">The clock supplying the local date for each chat request.</param>
    public ResponsesClient(HttpClient http, IOptions<OpenAiOptions> options, IResponseProgress trace,
        TimeProvider timeProvider) : this(CreateProvider(http, options, trace), options, trace, timeProvider) { }

    /// <summary>Creates a streaming client for a single run.</summary>
    /// <param name="provider">The host's OpenAI Responses chat client.</param>
    /// <param name="options">The validated credentials, model and deadline.</param>
    /// <param name="trace">The sink for visible protocol events.</param>
    /// <param name="timeProvider">The clock supplying the local date for each chat request.</param>
    public ResponsesClient(IChatClient provider, IOptions<OpenAiOptions> options, IResponseProgress trace,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
        _options = options.Value;
        _trace = trace;
        _provider = provider;
    }

    /// <summary>Creates the shared OpenAI provider for standard chat and lossless Responses streams.</summary>
    /// <param name="http">The host-owned transport.</param>
    /// <param name="options">Validated provider settings.</param>
    /// <param name="trace">The host's protocol diagnostics.</param>
    public static IChatClient CreateProvider(HttpClient http, IOptions<OpenAiOptions> options, IResponseProgress trace)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(trace);
        var settings = new ResponsesClientOptions
        {
            Transport = new HttpClientPipelineTransport(http),
            RetryPolicy = new ClientRetryPolicy(0),
            NetworkTimeout = TimeSpan.FromSeconds(options.Value.TimeoutSeconds)
        };
        settings.AddPolicy(new ResponseDiagnosticsPolicy(trace), PipelinePosition.PerCall);
        return new Provider(new ApiKeyCredential(options.Value.ApiKey), settings).AsIChatClient(options.Value.Model);
    }

    /// <inheritdoc/>
    public async Task<ModelTurn> SendAsync(AgentTask task, ToolContinuation? continuation, CancellationToken token)
    {
        var (request, structured) = await ResponsesRequestBuilder.BuildAsync(task, continuation, _options,
            _trace, _timeProvider, token);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        try
        {
            // The typed SDK normalizes absent usage to zero and rejects some hosted search statuses.
            // Use its protocol overload for turns where the original events drive evidence and recovery.
            var client = _provider.GetRequiredService<Provider>();
            using var body = BinaryContent.Create(BinaryData.FromObjectAsJson(request));
            var options = new RequestOptions { BufferResponse = false, CancellationToken = deadline.Token };
            using var response = (await client.CreateResponseAsync(body, options)).GetRawResponse();
            var stream = response.ContentStream ?? throw new EndOfStreamException("Missing response stream.");
            var reader = new ResponsesStreamReader(_trace, new ResponseParser(structured));
            return await reader.ReadStreamAsync(stream, deadline.Token);
        }
        catch (ClientResultException ex) when (ex.Status > 0)
        {
            throw ProviderFailure.ForStatus((HttpStatusCode)ex.Status);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new TimeoutException($"The model turn exceeded {_options.TimeoutSeconds} seconds.");
        }
    }

    internal static Uri Endpoint { get; } = new("https://api.openai.com/v1/responses");
    private readonly TimeProvider _timeProvider;
    private readonly IChatClient _provider;
    private readonly OpenAiOptions _options;
    private readonly IResponseProgress _trace;
}
#pragma warning restore OPENAI001
