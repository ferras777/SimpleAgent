using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace SimpleAgent.Hosting;

/// <summary>Checks that paired operand reads retain an explicitly repeated subject.</summary>
internal static class WorkSubject
{
    internal static void Validate(WorkItem item, ImmutableArray<string> steps)
    {
        if (!item.Validate || !item.Results.IsEmpty || item.Web || item.ConnectorId is not null
            || steps.Length != PAIRED_STEPS || WorkFormula.Parse(item, steps, FORMULA) is not { } formula
            || !UsesBothReads(formula) || WorkDocuments.Binding(item, steps[0]) is null
            || WorkDocuments.Binding(item, steps[1]) is null)
        {
            return;
        }

        string question = item.Goal.Split('\n')[0];
        var names = _subject.Matches(question).Select(match => match.Groups[NAME].Value).ToArray();
        if (names is not [var first, var second] || !first.Equals(second, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        for (int i = 0; i < FORMULA; i++)
        {
            var text = steps[i][(steps[i].IndexOf(END_BINDING, StringComparison.Ordinal) + END_BINDING.Length)..];
            if (!Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(first)}(?![\p{{L}}\p{{N}}_])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                throw WorkPlanIssue.Invalid(MISSING, "Repeat the shared subject in each operand read.", i + 1);
            }
        }
    }

    private static bool UsesBothReads(WorkFormula formula) =>
        formula.Left.StartsWith(FIRST, StringComparison.Ordinal)
            && formula.Right.StartsWith(SECOND, StringComparison.Ordinal)
        || formula.Left.StartsWith(SECOND, StringComparison.Ordinal)
            && formula.Right.StartsWith(FIRST, StringComparison.Ordinal);

    internal const string MISSING = "read_subject";
    private const int PAIRED_STEPS = 4;
    private const int FORMULA = 2;
    private const string FIRST = "F1.";
    private const string SECOND = "F2.";
    private const string END_BINDING = "] ";
    private const string NAME = "name";
    private static readonly Regex _subject = new(
        @"\b(?:(?<name>\p{Lu}[\p{L}-]+)['’]s\b|(?i:for|to|from|для)\s+(?<name>\p{Lu}[\p{L}-]+)\b)",
        RegexOptions.CultureInvariant);
}
