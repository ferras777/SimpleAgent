using SimpleAgent.Models.Tools;

namespace SimpleAgent.Hosting;

/// <summary>A complete coded record with the category and condition separate from its reported value.</summary>
/// <param name="Category">Subject or group named by the source.</param>
/// <param name="Condition">Status or measure applied to that subject.</param>
/// <param name="Value">Literal result field of the row.</param>
internal sealed record WorkRecord(string Category, string Condition, string Value)
{
    internal static WorkRecord? Parse(string quote)
    {
        if (quote.IndexOfAny(['\r', '\n']) >= 0)
        {
            return null;
        }
        var fields = quote.Split(SEPARATOR, StringSplitOptions.TrimEntries);
        return fields is [var code, var subject, var condition, var value] && code.Any(char.IsAsciiDigit)
            && code.All(c => char.IsLetterOrDigit(c) || c is DASH or UNDERSCORE) && subject.Any(char.IsLetter)
            && condition.Any(char.IsLetter) && value.Length > 0
            ? new(subject, condition, value) : null;
    }

    internal static IEnumerable<string> Lines(WorkSource source)
    {
        if (source.Tool == ToolNames.TABLE_READ)
        {
            return source.Cells;
        }
        IEnumerable<string> lines = source.Tool switch
        {
            ToolNames.PDF_READ_PAGE => DocumentRecords.Read(source.Tool, source.Excerpt),
            ToolNames.READ_FILE => source.Excerpt.ReplaceLineEndings("\n").Split('\n'),
            _ => []
        };
        return source.Truncated ? lines.SkipLast(1) : lines;
    }

    internal static bool Eligible(WorkConstraints constraints, WorkSource source, string quote)
    {
        var rows = Lines(source).Select(line => line.Trim()).ToArray();
        var records = rows.Select(Parse).OfType<WorkRecord>().ToArray();
        if (records.Length == 0)
        {
            return true;
        }
        if (Parse(quote) is not { } selected || !rows.Contains(quote.Trim(), StringComparer.Ordinal))
        {
            return false;
        }
        if (constraints.SharedSubject is { } subject && !WorkConstraints.Contains(selected.Category, subject))
        {
            return false;
        }
        return Matches(selected.Category, records.Select(row => row.Category), constraints)
            && Matches(selected.Condition, records.Select(row => row.Condition), constraints);
    }

    private static bool Matches(string selected, IEnumerable<string> candidates, WorkConstraints constraints)
    {
        bool Requested(string field) => WorkConstraints.Words(field)
            .All(word => constraints.Terms.Any(term => WorkConstraints.Equivalent(word, term)));
        return Requested(selected) || !candidates.Any(Requested);
    }

    internal static bool Supports(WorkConstraints constraints, string value, IReadOnlyList<string> records)
    {
        if (records is not [var first, var second]
            || Parse(first) is not { } left || Parse(second) is not { } right)
        {
            return true;
        }
        bool equal = left.Value.Equals(right.Value, StringComparison.OrdinalIgnoreCase);
        return constraints.Result switch
        {
            WorkResultKind.Name => equal && value.Equals(left.Value, StringComparison.OrdinalIgnoreCase),
            WorkResultKind.Equality when !constraints.AllowUnknown =>
                value.Equals(equal ? YES : NO, StringComparison.OrdinalIgnoreCase)
                || value.Equals(equal ? YES_RU : NO_RU, StringComparison.OrdinalIgnoreCase),
            _ => true
        };
    }

    private const char DASH = '-';
    private const char UNDERSCORE = '_';
    private const char SEPARATOR = '|';
    private const string YES = "yes";
    private const string NO = "no";
    private const string YES_RU = "да";
    private const string NO_RU = "нет";
}
