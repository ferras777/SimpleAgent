using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace SimpleAgent.Evaluation;

/// <summary>Evaluates a completed GAIA attempt without sending labels to a model.</summary>
/// <param name="correct">The official scorer verdict, if available.</param>
/// <param name="calls">Tool observations from this task only.</param>
/// <param name="expectedTools">Optional reference set, with an empty set meaning no tools.</param>
internal sealed class GaiaEvaluator(bool? correct, IReadOnlyList<ToolAttempt> calls, string[]? expectedTools)
    : IEvaluator
{
    /// <inheritdoc/>
    public ValueTask<EvaluationResult> EvaluateAsync(IEnumerable<ChatMessage> messages, ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null, IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var names = calls.Select(call => call.Name).ToHashSet(StringComparer.Ordinal);
        double? success = calls.Count == 0 ? null : calls.Count(c => c.Status == "completed") / (double)calls.Count;
        return ValueTask.FromResult(new EvaluationResult(
            new BooleanMetric(ANSWER_PRESENT, !string.IsNullOrWhiteSpace(modelResponse.Text)),
            new BooleanMetric(ANSWER_CORRECT, correct),
            new BooleanMetric(TOOL_SELECTION, expectedTools is null ? null : names.SetEquals(expectedTools)),
            new NumericMetric(TOOL_SUCCESS, success)));
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        [ANSWER_PRESENT, ANSWER_CORRECT, TOOL_SELECTION, TOOL_SUCCESS];

    private const string ANSWER_PRESENT = "answer_present";
    private const string ANSWER_CORRECT = "answer_correct";
    private const string TOOL_SELECTION = "tool_selection_exact";
    private const string TOOL_SUCCESS = "tool_success_rate";
}
