using System.Text.RegularExpressions;

namespace SimpleAgent.Hosting;

/// <summary>Checks a requested name against the same column of cited records across documents.</summary>
internal static class WorkEntities
{
    internal static bool Supported(string goal, WorkDraft draft, string[] required,
        IReadOnlyDictionary<string, WorkSource> sources)
    {
        if (required.Length < MIN_DOCUMENTS || !_selection.IsMatch(goal) || !_name.IsMatch(goal))
        {
            return true;
        }

        var rows = draft.Evidence.Claims.Select(claim => (Source: sources[claim.SourceId!], claim.Quote))
            .Where(row => required.Any(row.Source.Covers)).Distinct().ToArray();
        if (required.Any(file => !rows.Any(row => row.Source.Covers(file) &&
            Lines(row.Source.Excerpt).Any(line => Fields(line) is not null))))
        {
            return true;
        }

        string[] answer = Lines(draft.Answer);
        string name = _prefix.Replace(answer[0], string.Empty).Trim();
        if (name.Length == 0)
        {
            return false;
        }
        bool first = true;
        bool last = true;
        foreach (var (source, quote) in rows)
        {
            if (Fields(quote) is not { } fields
                || !Lines(source.Excerpt).Contains(quote.Trim(), StringComparer.Ordinal))
            {
                return false;
            }
            first &= name.Equals(fields[0], StringComparison.OrdinalIgnoreCase);
            last &= name.Equals(fields[^1], StringComparison.OrdinalIgnoreCase);
        }
        return (first || last) && answer.Skip(1).Where(line => Fields(line) is not null)
            .All(line => rows.Any(row => row.Quote.Trim() == line));
    }

    private static string[] Lines(string text) => text.Trim().ReplaceLineEndings()
        .Split(Environment.NewLine, StringSplitOptions.TrimEntries);

    private static string[]? Fields(string text)
    {
        var fields = text.Split(SEPARATOR, StringSplitOptions.TrimEntries);
        return fields.Length == COLUMN_COUNT && fields.All(field => field.Length > 0) ? fields : null;
    }

    private const int MIN_DOCUMENTS = 2;
    private const int COLUMN_COUNT = 3;
    private const char SEPARATOR = '|';
    private const RegexOptions OPTIONS = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking;
    private static readonly Regex _selection = new(@"\b(which|who|како[йея]|кто|какую)\b", OPTIONS);
    private static readonly Regex _name = new(@"\b(name|название|имя|наименование)\b", OPTIONS);
    private static readonly Regex _prefix = new(@"^(result|answer|результат|ответ)\s*:\s*", OPTIONS);
}
