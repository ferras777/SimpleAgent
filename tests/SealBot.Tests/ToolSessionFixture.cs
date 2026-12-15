using SimpleAgent.Mcp;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SealBot.Tests;

internal sealed class ToolSessionFixture : IMcpSession
{
    internal ToolSessionFixture(string name) =>
        ConnectedServers = new Dictionary<string, string[]> { [name] = ["read"] };

    public Task<ToolExecution> ExecuteAsync(FunctionCall call, CancellationToken token) =>
        throw new NotSupportedException();

    public ValueTask DisposeAsync()
    {
        Disposals++;
        return CloseError is null ? ValueTask.CompletedTask : ValueTask.FromException(CloseError);
    }

    public IReadOnlyDictionary<string, string[]> ConnectedServers { get; }
    public IReadOnlyList<ExternalToolDefinition> Definitions => [];
    internal Exception? CloseError { get; init; }
    internal int Disposals { get; private set; }
}
