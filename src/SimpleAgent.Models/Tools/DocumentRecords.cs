using System.Text.Json;
using System.Text.RegularExpressions;

namespace SimpleAgent.Models.Tools;

/// <summary>Matches exact records against complete PDF lines and individual spreadsheet cells.</summary>
public static class DocumentRecords
{
    /// <summary>Finds the position of an explicit request for a verbatim record from a named file.</summary>
    /// <param name="question">User instruction containing the requested file order.</param>
    /// <param name="file">Exact name of the attached file.</param>
    public static int Position(string question, string file)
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

    /// <summary>Returns complete lines or cell values present in a successful read.</summary>
    /// <param name="tool">Reader that produced the output.</param>
    /// <param name="output">Observed passage or JSON table.</param>
    public static IEnumerable<string> Read(string tool, string output)
    {
        if (tool == ToolNames.PDF_READ_PAGE)
        {
            string[] lines = output.Split('\n');
            int first = lines[0].Contains(FIRST_OFFSET, StringComparison.Ordinal) ? 1 : CONTINUATION_START;
            int end = lines[0].EndsWith(END, StringComparison.Ordinal) ? lines.Length : lines.Length - 1;
            return lines.Take(end).Skip(first).Where(line => line.Length > 0);
        }
        if (tool != ToolNames.TABLE_READ)
        {
            return [];
        }
        try
        {
            using var json = JsonDocument.Parse(output);
            var root = json.RootElement;
            return root.ValueKind switch
            {
                JsonValueKind.Array => [.. root.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Array)
                    .SelectMany(row => row.EnumerateArray()).Where(IsText).Select(cell => cell.GetString()!)],
                JsonValueKind.Object => [.. root.EnumerateObject().Select(pair => pair.Value)
                    .Where(IsText).Select(cell => cell.GetString()!)],
                _ => []
            };
        }
        catch (JsonException)
        {
            // A clipped observation cannot prove the bounds of its last cell.
            return [];
        }
    }

    /// <summary>Checks for an explicit restriction to the current signed PDF version.</summary>
    /// <param name="question">Original request, before decomposition into individual reads.</param>
    public static bool RequiresCurrentSignedPage(string question) => _current.IsMatch(question);

    private static bool IsText(JsonElement value) => value.ValueKind == JsonValueKind.String;

    private const int CONTINUATION_START = 2;
    private const string FIRST_OFFSET = "offset=0 ";
    private const string END = "end of page";
    private const RegexOptions OPTIONS = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex _current = new(
        @"\b(?:(?:current\s+signed|signed\s+current)\s+(?:page|revision|version|copy|pdf)|" +
        @"(?:текущ|актуальн)\w+\s+подписанн\w+\s+(?:верси|страниц|копи)\w+)\b", OPTIONS);
    private static readonly Regex _request = new(
        @"\b(?:(?:exact|verbatim)(?:\s+[\p{L}-]+){0,3}\s+(?:line|row|record)\s+from|" +
        @"(?:точную|дословную|исходную)(?:\s+[\p{L}-]+){0,3}\s+(?:строку|запись)\s+из)\s+[""`«]?", OPTIONS);
}
