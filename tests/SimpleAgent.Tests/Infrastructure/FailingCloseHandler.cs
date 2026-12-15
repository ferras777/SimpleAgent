namespace SimpleAgent.Tests;

internal sealed class FailingCloseHandler : DelegatingHandler
{
    internal FailingCloseHandler() : base(new HttpClientHandler { UseProxy = false }) { }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            Disposals++;
            throw new IOException("HTTP cleanup failed.");
        }
    }

    internal int Disposals { get; private set; }
}
