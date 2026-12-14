namespace SimpleAgent.Tests;

internal sealed class CloseProbe : IAsyncDisposable, IDisposable
{
    internal CloseProbe(Action close) => _close = close;

    public void Dispose() => _close();

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        _close();
    }

    private readonly Action _close;
}
