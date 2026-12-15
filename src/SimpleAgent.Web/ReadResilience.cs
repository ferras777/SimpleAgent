using System.Net;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace SimpleAgent.Tools;

/// <summary>Retries a rejected public read once inside its existing deadline and network restrictions.</summary>
internal static class ReadResilience
{
    internal static HttpMessageHandler Wrap(HttpMessageHandler transport)
    {
        var retry = new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 1,
            Delay = TimeSpan.FromMilliseconds(RETRY_DELAY_MS),
            ShouldRetryAfterHeader = true,
            ShouldHandle = static args => ValueTask.FromResult(args.Outcome.Result?.StatusCode is
                HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout)
        };
        retry.DisableForUnsafeHttpMethods();
        var pipeline = new ResiliencePipelineBuilder<HttpResponseMessage>().AddRetry(retry).Build();
        return new ResilienceHandler(pipeline) { InnerHandler = transport };
    }

    private const int RETRY_DELAY_MS = 250;
}
