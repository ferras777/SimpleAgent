using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI.Embeddings;

namespace SimpleAgent.OpenAI;

/// <summary>Creates a local embedding generator independent of the research provider and its credentials.</summary>
public static class LocalEmbeddings
{
    /// <summary>Uses the OpenAI-compatible embedding protocol on a trusted loopback service.</summary>
    /// <param name="http">Dedicated transport without redirects or proxy forwarding.</param>
    /// <param name="endpoint">Validated loopback service base URI.</param>
    /// <param name="model">Model identifier for the local service.</param>
    public static IEmbeddingGenerator<string, Embedding<float>> Create(HttpClient http, Uri endpoint, string model)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        if (!endpoint.IsAbsoluteUri || !endpoint.IsLoopback || endpoint.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException("Local embeddings require a loopback endpoint.", nameof(endpoint));
        }
        var settings = new global::OpenAI.OpenAIClientOptions
        {
            Endpoint = endpoint,
            Transport = new HttpClientPipelineTransport(http),
            RetryPolicy = new ClientRetryPolicy(0)
        };
        return new EmbeddingClient(model, new ApiKeyCredential(LOCAL_KEY), settings).AsIEmbeddingGenerator();
    }

    private const string LOCAL_KEY = "local";
}
