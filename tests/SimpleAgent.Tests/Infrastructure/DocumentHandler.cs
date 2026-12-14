using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class DocumentHandler : HttpMessageHandler
{
    internal DocumentHandler(Func<Uri, HttpResponseMessage> respond) => _respond = respond;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Null(request.Headers.Authorization);
        Assert.False(request.Headers.Contains("Cookie"));
        Urls.Add(request.RequestUri!);
        return Task.FromResult(_respond(request.RequestUri!));
    }

    internal List<Uri> Urls { get; } = [];
    private readonly Func<Uri, HttpResponseMessage> _respond;
}
