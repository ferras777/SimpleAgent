using SimpleAgent.Hosting;

namespace SealBot.Tests;

internal sealed class WaitingWorker : IWorkEngine
{
    public async Task<WorkItem> StartAsync(string name, string goal, string[] files, bool web, bool planOnly,
        Action<WorkItem>? progress, CancellationToken token)
    {
        Started.SetResult();
        try
        {
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException();
        }
        finally
        {
            Cancelled = token.IsCancellationRequested;
        }
    }

    public Task<WorkItem> ContinueAsync(string name, bool retry, Action<WorkItem>? progress, CancellationToken token) =>
        throw new NotSupportedException();

    public Task<WorkItem> ReplanAsync(string name, Action<WorkItem>? progress, CancellationToken token) =>
        throw new NotSupportedException();

    internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal bool Cancelled { get; private set; }
}
