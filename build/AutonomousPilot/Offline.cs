namespace AutonomousPilot;

/// <summary>Responds locally during the budget rehearsal.</summary>
internal sealed class Offline : HttpMessageHandler
{
    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(new HttpResponseMessage());
}
