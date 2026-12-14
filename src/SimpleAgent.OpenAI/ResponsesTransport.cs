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

/// <summary>Owns HTTP headers, cancellation, provider failures and stream lifetime.</summary>
internal sealed class ResponsesTransport : IResponsesTransport
{
    internal ResponsesTransport(HttpClient http, OpenAiOptions options, IResponseProgress trace,
        IResponsesStreamReader reader)
    {
        _http = http;
        _options = options;
        _trace = trace;
        _reader = reader;
    }

    /// <inheritdoc/>
    public async Task<ModelTurn> SendAsync(Dictionary<string, object> payload, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = JsonContent.Create(payload);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        try
        {
            using var response = await _http.SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (_trace is IResponseDiagnostics httpTrace)
            {
                string requestId = response.Headers.TryGetValues("x-request-id", out var ids)
                    ? string.Join(", ", ids) : "unreported";
                httpTrace.Trace("HTTP response", $"{(int)response.StatusCode} {response.StatusCode} · {requestId}");
            }
            if (!response.IsSuccessStatusCode)
            {
                string hint = (int)response.StatusCode switch
                {
                    (int)System.Net.HttpStatusCode.Unauthorized => "Check OPENAI_API_KEY.",
                    (int)System.Net.HttpStatusCode.TooManyRequests => "Check quota and rate limits.",
                    _ => "Check model access, service availability and tool support."
                };
                throw new HttpRequestException($"OpenAI returned HTTP {(int)response.StatusCode}. {hint}");
            }

            using Stream stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            return await _reader.ReadStreamAsync(stream, deadline.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new TimeoutException($"The model turn exceeded {_options.TimeoutSeconds} seconds.");
        }
    }

    internal static Uri Endpoint { get; } = new("https://api.openai.com/v1/responses");
    private readonly IResponsesStreamReader _reader;
    private readonly HttpClient _http;
    private readonly OpenAiOptions _options;
    private readonly IResponseProgress _trace;
}
