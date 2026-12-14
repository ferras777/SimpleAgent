using System.Net;
using SimpleAgent.Evaluation;
using SimpleAgent.Hosting;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class CountingHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }

    public int Calls { get; private set; }
}
