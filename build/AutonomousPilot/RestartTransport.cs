using System.Text;
using System.Text.Json;

namespace AutonomousPilot;

/// <summary>Simulates model replies and exits the isolated child during its second request.</summary>
/// <param name="interrupt">Whether this is the disposable worker process.</param>
internal sealed class RestartTransport(bool interrupt) : HttpMessageHandler
{
    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (interrupt && Calls == 1)
        {
            Environment.Exit(INTERRUPTED);
        }
        if (++Calls > RECOVERY_CALLS)
        {
            throw new InvalidOperationException("The restarted engine attempted to repeat a completed step.");
        }
        string text = interrupt ? FIRST : Calls == 1 ? CATCH_UP : LAST;
        var content = new[] { new { type = "output_text", text } };
        var output = new[] { new { type = "message", content } };
        var response = new { id = "fixture", output, usage = new { total_tokens = TOKENS } };
        var frame = new { type = "response.completed", response };
        string body = $"data: {JsonSerializer.Serialize(frame)}\n\n";
        return Task.FromResult(new HttpResponseMessage
        {
            Content = new StringContent(body, Encoding.UTF8, "text/event-stream")
        });
    }

    internal int Calls { get; private set; }

    internal const int RECOVERY_CALLS = 2;
    internal const string CATCH_UP = "queued-result";
    internal const int INTERRUPTED = 73;
    internal const string FIRST = "prior-result";
    internal const string LAST = "resumed-result";
    private const int TOKENS = 7;
}
