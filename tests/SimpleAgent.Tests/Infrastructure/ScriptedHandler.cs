using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Demo;
using SimpleAgent.Evaluation;
using SimpleAgent.Hosting;
using SimpleAgent.Logic;
using SimpleAgent.OpenAI;
using SimpleAgent.Terminal;
using SimpleAgent.Tools;
using Spectre.Console;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class ScriptedHandler : HttpMessageHandler
{
    internal ScriptedHandler(params string[] streams) => _streams = streams;

    internal Func<JsonElement, string>? Respond { get; init; }

    public List<JsonElement> Requests { get; } = [];
    public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken token)
    {
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.openai.com/v1/responses", request.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var payload = json.RootElement.Clone();
        int index;
        lock (Requests)
        {
            index = Requests.Count;
            Requests.Add(payload);
        }
        return new HttpResponseMessage(Status)
        {
            Content = new StringContent(Respond?.Invoke(payload) ?? _streams[index], Encoding.UTF8, "text/event-stream")
        };
    }

    private readonly string[] _streams;
}
