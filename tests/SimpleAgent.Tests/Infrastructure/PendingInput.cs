using SimpleAgent.Hosting;
using SimpleAgent.Terminal;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class PendingInput : TextReader
{
    public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        Started.SetResult();
        return new(_reply.Task.WaitAsync(cancellationToken));
    }

    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<string?> _reply = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
