using System.Text.RegularExpressions;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Models.Runs;

/// <summary>Restores only recognizable citation formatting for a unique pair of complete local records.</summary>
internal static class RecordReport
{
    internal static string? Label(AgentTask task)
    {
        if (task.Files.Length != PAIR || !task.ExternalTools.IsEmpty || !task.Passages.IsEmpty
            || task.SkillInstructions is not null || task.PreviousResponse is not null)
        {
            return null;
        }
        int first = DocumentRecords.Position(task.Question, task.Files[0].Name);
        int second = DocumentRecords.Position(task.Question, task.Files[1].Name);
        return first >= 0 && second >= 0 && first != second ? RequestedResult.ReportLabel(task.Question) : null;
    }

    internal static bool ConfirmsAfterMiss(AgentTask task, RunResult draft, TaskCheckpoint miss)
    {
        if (task.ReportPrefix is null || miss is not { Verified: false, Marker: { } marker }
            || !CodedRecord.RequestsName(task.Question.Split(LINE_END)[0])
            || _literal.IsMatch(task.Question) || RecordSelection.Words(marker).Count() < MIN_PHRASE_WORDS
            || task.Question.Split(LINE_END)[0].IndexOfAny(_quotes) >= 0
            || !task.Question.Split(LINE_END)[0].Contains(marker, StringComparison.OrdinalIgnoreCase)
            || Render(task, draft) != draft.Answer)
        {
            return false;
        }

        var reads = draft.Executions.SkipWhile(read => read.Checkpoint != miss).ToArray();
        // Failed checks retain the reader's source on the checkpoint, never as successful evidence.
        if (reads.Length < PAIR || reads[0].Call.Name != ToolNames.READ_FILE)
        {
            return false;
        }
        string source = miss.Source.Split(HANDLE_SEPARATOR)[^1];
        var records = draft.Answer.Split(LINE_END).Skip(1);
        return reads.Skip(1).Where(read => read.Call.Name == ToolNames.READ_FILE && read.Error is null
                && read.Checkpoint is null && read.DocumentName == source)
            .SelectMany(read => read.Output.ReplaceLineEndings(LF).Split(LINE_END))
            .Any(line => records.Contains(line) && CodedRecord.Parse(line) is { } row
                && marker.StartsWith(row.Category + " ", StringComparison.OrdinalIgnoreCase));
    }

    internal static string? Render(AgentTask task, RunResult draft)
    {
        if (Label(task) is not { } label)
        {
            return null;
        }
        var files = task.Files.Select(file => (File: file, Index: DocumentRecords.Position(task.Question, file.Name)))
            .OrderBy(file => file.Index).ToArray();
        string goal = task.Question.Split(LINE_END)[0];
        var terms = RecordSelection.Words(goal).ToArray();
        var first = Candidates(files[0].File, task.Question, terms, draft);
        var second = Candidates(files[1].File, task.Question, terms, draft);
        if (first.Length == 0 || second.Length == 0)
        {
            return null;
        }

        var pair = SelectPair(goal, first, second);
        if (pair is not (var left, var right) || left.Text == right.Text)
        {
            return null;
        }

        string[] lines = draft.Answer.Trim().ReplaceLineEndings(LF).Split(LINE_END, StringSplitOptions.TrimEntries);
        if (lines.Length is not (PAIR or REPORT_LINES)
            || !lines[0].StartsWith(label, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        string value = lines[0][label.Length..].Trim();
        int split = value.IndexOf(PIPE);
        if (split >= 0)
        {
            if (value[(split + 1)..].Trim() != left.Text)
            {
                return null;
            }
            value = value[..split].Trim();
        }
        if (lines.Length == PAIR ? split < 0 : !left.Matches(lines[1], draft))
        {
            return null;
        }
        if (!right.Matches(lines[^1], draft))
        {
            return null;
        }
        string answer = $"{label} {value}\n{left.Text}\n{right.Text}";
        return RequestedResult.Supported(task.Question, answer, [left.Text, right.Text]) ? answer : null;
    }

    private static (RecordCitation Left, RecordCitation Right)? SelectPair(string goal,
        RecordCitation[] first, RecordCitation[] second)
    {
        if (first is [var left] && second is [var right])
        {
            return CodedRecord.CanRender(goal, left.Record, right.Record) ? (left, right) : null;
        }

        // A roster can list several names for one field. Require a single common entry.
        if (!CodedRecord.RequestsName(goal) || first.Any(row => !row.Record.SameField(first[0].Record))
            || second.Any(row => !row.Record.SameField(second[0].Record)))
        {
            return null;
        }
        var matches = first.Join(second, row => row.Record.Value, row => row.Record.Value,
            (a, b) => (Left: a, Right: b), StringComparer.OrdinalIgnoreCase).Take(PAIR).ToArray();
        return matches is [var match] && CodedRecord.CanRender(goal, match.Left.Record, match.Right.Record)
            ? match : null;
    }

    private static RecordCitation[] Candidates(Attachment file, string question, string[] terms, RunResult draft)
    {
        bool signed = file.Pdf is not null && DocumentRecords.RequiresCurrentSignedPage(question);
        bool Mentioned(string field) => RecordSelection.Words(field)
            .All(word => terms.Any(term => RecordSelection.Equivalent(word, term)));
        return [.. draft.Executions.Where(read => read.Error is null && read.DocumentName == file.Name
                && (!signed || read.CurrentSignedPage))
            .SelectMany(read => DocumentRecords.Complete(read.Call.Name, read.Output, read.Cells, truncated: false))
            .Select(line => line.Trim()).Distinct(StringComparer.Ordinal)
            .Select(text => (Text: text, Row: CodedRecord.Parse(text)))
            .Where(item => item.Row is { } row && Mentioned(row.Category) && Mentioned(row.Condition))
            .Select(item => new RecordCitation(file.Name, item.Text, item.Row!))];
    }

    private static readonly Regex _literal = new(
        @"(?i)\b(?:find|search|check|verify|contains?|phrase|literal\w*|verbatim|marker|expected_text|" +
        @"exact (?:text|words?)|найди\w*|проверь\w*|фраз\w*|дослов\w*)\b",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly char[] _quotes = ['"', '\'', '‘', '“', '«', '`'];
    private const char HANDLE_SEPARATOR = '/';
    private const int MIN_PHRASE_WORDS = 2;
    private const int PAIR = 2;
    private const int REPORT_LINES = 3;
    private const char PIPE = '|';
    private const char LINE_END = '\n';
    private const string LF = "\n";
}
