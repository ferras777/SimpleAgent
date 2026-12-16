using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

[Collection(nameof(ProcessStartupCollection))]
[Trait("Category", "Web")]
public sealed class BrowserCleanupTests
{
    [Theory]
    [InlineData("first")]
    [InlineData("browser")]
    [InlineData("playwright")]
    public async Task EveryResourceGetsOneCloseAttemptInOrderAsync(string failing)
    {
        var order = new List<string>();
        var failure = new IOException(failing);
        CloseProbe Resource(string name) => new(() =>
        {
            order.Add(name);
            if (name == failing)
            {
                throw failure;
            }
        });

        var error = await Record.ExceptionAsync(() => InteractiveWebSession.CloseAsync(
            [Resource("first"), Resource("second")], Resource("browser"), Resource("playwright"),
            Resource("gate")).AsTask());

        Assert.Equal(["first", "second", "browser", "playwright", "gate"], order);
        Assert.Same(failure, error);
    }

    [Fact]
    public async Task MultipleFailuresAreReportedInCleanupOrderAsync()
    {
        var page = new CloseProbe(() => throw new IOException("page"));
        var browser = new CloseProbe(() => throw new InvalidOperationException("browser"));
        var gate = new CloseProbe(() => throw new IOException("gate"));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            InteractiveWebSession.CloseAsync([page], browser, null, gate).AsTask());

        var failures = Assert.IsType<AggregateException>(error.InnerException);
        Assert.Equal(["page", "browser", "gate"], failures.InnerExceptions.Select(item => item.Message));
    }

    [Fact]
    public async Task CancellingAReadAndClosingTheSessionStopsOutstandingPageRequestsAsync()
    {
        var transport = new PendingPageRequest();
        var session = new InteractiveWebSession(transport);
        using var cancel = new CancellationTokenSource();
        var timeout = TimeSpan.FromSeconds(15);
        var read = session.ReadAsync(new Uri("https://example.org/page"), [], "", cancel.Token);
        try
        {
            await transport.Started.Task.WaitAsync(timeout);
            await cancel.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read.WaitAsync(timeout));
        }
        finally
        {
            await cancel.CancelAsync();
            await session.DisposeAsync().AsTask().WaitAsync(timeout);
        }

        await transport.Stopped.Task.WaitAsync(timeout);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailingCancellationCallbackStillClosesTheContextAndLifetimeAsync(bool closeFails)
    {
        var lifetime = new CancellationTokenSource();
        lifetime.Token.Register(() => throw new InvalidOperationException("Request callback failed."));
        int attempts = 0;

        var error = await Assert.ThrowsAsync<AggregateException>(() => InteractivePage.CloseAsync(lifetime, () =>
        {
            attempts++;
            return closeFails ? Task.FromException(new IOException("Context failure.")) : Task.CompletedTask;
        }).AsTask());

        Assert.Equal("Request callback failed.", Assert.Single(error.InnerExceptions).Message);
        Assert.Equal(closeFails, error.Data["InteractivePage.CleanupError"] is IOException);
        Assert.Equal(1, attempts);
        Assert.Throws<ObjectDisposedException>(() => lifetime.Token);
    }
}
