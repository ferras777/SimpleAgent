using System.Text.RegularExpressions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Verifies standalone verbatim lines requested from named text attachments.</summary>
internal static class RequestedLines
{
    internal static bool Supported(AgentTask task, RunResult draft)
    {
        if (task.HostValidatesEvidence || task.ExtractFacts || task.AnswerOnly)
        {
            return true;
        }
        var files = task.Files.IsEmpty && task.Attachment is { } one ? [one] : task.Files;
        var requests = files.Where(file => file.HasText)
            .Select(file => (file.Name, Index: Position(task.Question, file.Name)))
            .Where(file => file.Index >= 0).OrderBy(file => file.Index).ToArray();
        if (requests.Length == 0)
        {
            return true;
        }

        bool allowHeader = _headerRequest.IsMatch(task.Question);
        string[] answer = Lines(draft.Answer);
        int next = 0;
        foreach (var (name, _) in requests)
        {
            var candidates = draft.Executions.Where(read => read.Error is null
                && read.Call.Name == ToolNames.READ_FILE && read.Origin == name)
                .SelectMany(read => DataLines(read.Output, allowHeader)).ToHashSet(StringComparer.Ordinal);
            int found = Array.FindIndex(answer, next, candidates.Contains);
            if (found < 0)
            {
                return false;
            }
            next = found + 1;
        }
        return true;
    }

    private static int Position(string question, string file)
    {
        foreach (Match match in _request.Matches(question))
        {
            var rest = question.AsSpan(match.Index + match.Length);
            if (rest.StartsWith(file, StringComparison.OrdinalIgnoreCase)
                && (rest.Length == file.Length || !char.IsLetterOrDigit(rest[file.Length])))
            {
                return match.Index;
            }
        }
        return -1;
    }

    private static IEnumerable<string> DataLines(string output, bool allowHeader)
    {
        var lines = Lines(output);
        if (!allowHeader && lines.Length > 1)
        {
            var fields = lines[0].Split([PIPE, TAB], StringSplitOptions.TrimEntries);
            if (fields.Length > 1 && fields.Any(field => _column.IsMatch(field)))
            {
                return lines.Skip(1);
            }
        }
        return lines;
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings()
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private const char PIPE = '|';
    private const char TAB = '\t';
    private const RegexOptions OPTIONS = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking;
    private static readonly Regex _request = new(
        @"\b(?:(?:exact|verbatim)(?:\s+[\p{L}-]+){0,3}\s+(?:line|row)\s+from|" +
        @"(?:точную|дословную|исходную)(?:\s+[\p{L}-]+){0,3}\s+строку\s+из)\s+[""`«]?", OPTIONS);
    private static readonly Regex _headerRequest = new(@"\b(headers?|заголов\w*)\b", OPTIONS);
    private static readonly Regex _column = new(
        @"(?:^|\s)name$|^(?:measure|record|название|имя|наименование|показатель)(?:\s|$)", OPTIONS);
}
