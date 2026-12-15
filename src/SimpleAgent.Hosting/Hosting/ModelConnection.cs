namespace SimpleAgent.Hosting;

/// <summary>Owns the transport and disposes it when the session ends.</summary>
internal sealed class ModelConnection : IModelConnection, IDisposable
{
    internal ModelConnection(HttpMessageHandler handler) =>
        Http = new HttpClient(new ModelCircuitHandler(handler)) { Timeout = Timeout.InfiniteTimeSpan };

    /// <inheritdoc/>
    public void Dispose() => Http.Dispose();

    public HttpClient Http { get; }
}
