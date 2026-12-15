using SimpleAgent.Abstractions;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Tests;

internal sealed class RecordingExternalTools : IExternalTools
{
    internal RecordingExternalTools(string name, bool approve = false) =>
        Definitions = [new ExternalToolDefinition(name, "Remote operation", """{"type":"object"}""")
            { RequiresApproval = approve }];

    public Task<ToolExecution> ExecuteAsync(FunctionCall call, CancellationToken token)
    {
        Calls.Add(call);
        return Task.FromResult(ToolExecution.FromExternalTool(call, "remote"));
    }

    public IReadOnlyList<ExternalToolDefinition> Definitions { get; }
    internal List<FunctionCall> Calls { get; } = [];
}
