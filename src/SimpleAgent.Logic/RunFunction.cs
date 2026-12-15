using Microsoft.Extensions.AI;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Logic;

/// <summary>Bridges a named framework invocation to the validated tool dispatcher for one model turn.</summary>
internal sealed class RunFunction : AIFunction
{
    private RunFunction(string name, RunContext run, AgentTask turn)
    {
        Name = name;
        _run = run;
        _turn = turn;
    }

    /// <inheritdoc/>
    public override string Name { get; }

    internal static void Bind(RunContext run, AgentTask turn, List<AITool> functions)
    {
        // Never register model-supplied names. Unknown calls still need an ordered error with the original ID.
        foreach (var name in turn.Tools.Append(UNLISTED).Distinct(StringComparer.Ordinal))
        {
            var function = new RunFunction(name, run, turn);
            functions.Add(turn.ExternalTools.TryGetValue(name, out var tool) && tool.RequiresApproval
                ? new ApprovalRequiredAIFunction(function) : function);
        }
    }

    // Keep the original argument string, including malformed JSON, for the existing tool-specific validators.
    internal static FunctionCallContent Request(AgentTask turn, FunctionCall call) =>
        new(call.Id.Value, Binding(turn, call), new Dictionary<string, object?> { [CALL] = call });

    private static string Binding(AgentTask turn, FunctionCall call) =>
        turn.Tools.Contains(call.Name) ? call.Name : UNLISTED;

    internal static FunctionCall Original(AIFunctionArguments arguments) =>
        arguments.TryGetValue(CALL, out var value) && value is FunctionCall call ? call
            : throw new InvalidDataException("Missing original tool call.");

    /// <inheritdoc/>
    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments,
        CancellationToken cancellationToken)
    {
        var call = Original(arguments);
        if (Binding(_turn, call) != Name)
        {
            throw new InvalidDataException("Mismatched framework tool binding.");
        }

        var execution = await _run.ExecuteAsync(_turn, call, cancellationToken);
        return new FunctionResultContent(call.Id.Value, execution.Output) { RawRepresentation = execution };
    }

    private const string CALL = "call";
    private const string UNLISTED = "__unlisted";
    private readonly RunContext _run;
    private readonly AgentTask _turn;
}
