using System.Security;
using System.Text;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Builds a bounded, escaped view of successful research for a separate reviewer.</summary>
internal static class ReviewHandoff
{
    internal static string Create(string question, RunResult draft)
    {
        var data = new StringBuilder();
        data.AppendLine($"<question>{SecurityElement.Escape(question)}</question>");
        data.AppendLine($"<draft>{SecurityElement.Escape(draft.Answer)}</draft>");
        if (data.Length > LIMIT)
        {
            throw new InvalidDataException("Question and draft exceed the review context limit.");
        }

        var query = new EvidenceQuery(question);
        var ranked = draft.Executions.Reverse().Where(item => item.Error is null)
            .DistinctBy(item => (item.Call.Name, item.Call.Arguments, item.Output))
            .Select(item => (Item: item, Match: query.Locate(item.Output)))
            .OrderByDescending(entry => entry.Match.Score).ToArray();
        int sourceLimit = ranked.Length == 0 ? LIMIT : data.Length + (LIMIT - data.Length) / SOURCE_DIVISOR;
        foreach (var source in draft.Sources)
        {
            string entry = $"<source>{SecurityElement.Escape(source.Url)}</source>{Environment.NewLine}";
            if (data.Length + entry.Length <= sourceLimit)
            {
                data.Append(entry);
            }
        }

        // A single large result should remain whole when its smaller neighbors also fit.
        long total = data.Length;
        foreach (var (item, _) in ranked)
        {
            total += Prefix(item).Length + _suffix.Length;
            if (total + item.Output.Length > LIMIT)
            {
                total = LIMIT + 1;
                break;
            }
            total += SecurityElement.Escape(item.Output).Length;
        }
        int remaining = ranked.Length;
        foreach (var (item, match) in ranked)
        {
            string prefix = Prefix(item);
            int share = (LIMIT - data.Length) / (total <= LIMIT ? 1 : Math.Min(remaining--, PRIORITY_RESULTS));
            int room = share - prefix.Length - _suffix.Length;
            if (room < 0)
            {
                continue;
            }
            string? output = Excerpt(item.Output, match.Start, room);
            if (output is not null)
            {
                data.Append(prefix).Append(output).Append(_suffix);
            }
        }
        return data.ToString();
    }

    private static string Prefix(ToolExecution item) =>
        $"<evidence tool=\"{SecurityElement.Escape(item.Call.Name)}\">" +
        $"<arguments>{SecurityElement.Escape(item.Call.Arguments)}</arguments><output>";

    private static string? Excerpt(string text, int focus, int room)
    {
        if (text.Length <= room && SecurityElement.Escape(text) is { } full && full.Length <= room)
        {
            return full;
        }

        int length = Math.Min(text.Length, room - OMISSION.Length * EDGES);
        while (length > 0)
        {
            int start = Math.Clamp(focus - length / LEAD_DIVISOR, 0, text.Length - length);
            int end = start + length;
            if (char.IsLowSurrogate(text[start]))
            {
                start++;
            }
            if (char.IsHighSurrogate(text[end - 1]))
            {
                end--;
            }
            if (end <= start)
            {
                return null;
            }
            string passage = (start > 0 ? OMISSION : "") + SecurityElement.Escape(text[start..end])
                + (end < text.Length ? OMISSION : "");
            if (passage.Length <= room)
            {
                return passage;
            }
            length /= REDUCTION_FACTOR;
        }
        return null;
    }

    internal const int LIMIT = 32_768;
    private const int PRIORITY_RESULTS = 4;
    private const int SOURCE_DIVISOR = 4;
    private const int LEAD_DIVISOR = 4;
    private const int REDUCTION_FACTOR = 2;
    private const int EDGES = 2;
    private const string OMISSION = "[... excerpt ...]";
    private static readonly string _suffix = "</output></evidence>" + Environment.NewLine;
}
