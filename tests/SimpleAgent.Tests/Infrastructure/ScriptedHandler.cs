using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SimpleAgent.Demo;
using SimpleAgent.Abstractions;
using SimpleAgent.Tools;
using SimpleAgent.Evaluation;
using SimpleAgent.Logic;
using SimpleAgent.Hosting;
using SimpleAgent.OpenAI;
using SimpleAgent.Terminal;
using Spectre.Console;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class ScriptedHandler : HttpMessageHandler
{
    internal ScriptedHandler(params string[] streams) => _streams = streams;

    public List<JsonElement> Requests { get; } = [];
    public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken token)
    {
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.openai.com/v1/responses", request.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        Requests.Add(json.RootElement.Clone());
        return new HttpResponseMessage(Status)
        {
            Content = new StringContent(_streams[Requests.Count - 1], Encoding.UTF8, "text/event-stream")
        };
    }

    private readonly string[] _streams;
}
