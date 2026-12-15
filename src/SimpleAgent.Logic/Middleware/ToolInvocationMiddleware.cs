using Microsoft.Extensions.AI;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Validates framework call identities and reports successful or rejected tool executions.</summary>
/// <param name="run">The task whose observer receives the correlated events.</param>
internal sealed class ToolInvocationMiddleware(RunContext run)
{
    internal async ValueTask<object?> InvokeAsync(FunctionInvocationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var call = RunFunction.Original(context.Arguments);
        if (context.CallContent.CallId != call.Id.Value || context.CallContent.Name != context.Function.Name)
        {
            throw new InvalidDataException("Mismatched invocation identity.");
        }

        run.Start(call);
        var result = await context.Function.InvokeAsync(context.Arguments, token);
        if (result is not FunctionResultContent { RawRepresentation: ToolExecution execution } content
            || content.CallId != call.Id.Value || execution.Call != call)
        {
            throw new InvalidDataException("Mismatched tool result.");
        }

        run.Finish(execution);
        return result;
    }
}
