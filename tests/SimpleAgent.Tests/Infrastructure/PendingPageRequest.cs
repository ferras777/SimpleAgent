using SimpleAgent.Tools;

namespace SimpleAgent.Tests;

internal sealed class PendingPageRequest : IBrowserTransport
{
    public async Task<BrowserResource> FetchResourceAsync(Uri url, CancellationToken token, Uri? origin = null)
    {
        if (origin is null)
        {
            return new BrowserResource(url, "text/html", "<script>fetch('/pending')</script>"u8.ToArray(), "");
        }

        Started.TrySetResult();
        try
        {
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("Expected page shutdown.");
        }
        finally
        {
            Stopped.TrySetResult();
        }
    }

    internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Stopped { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
