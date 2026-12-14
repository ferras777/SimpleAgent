using System.Net;

namespace SimpleAgent.OpenAI;

/// <summary>Classifies failed provider requests without exposing response bodies or adding billable retries.</summary>
internal static class ProviderFailure
{
    internal static HttpRequestException ForStatus(HttpStatusCode status)
    {
        string hint = status switch
        {
            HttpStatusCode.Unauthorized => "Check OPENAI_API_KEY.",
            HttpStatusCode.TooManyRequests => "Check quota and rate limits.",
            _ => "Check model access, service availability and tool support."
        };

        return new HttpRequestException($"OpenAI returned HTTP {(int)status}. {hint}", null, status);
    }
}
