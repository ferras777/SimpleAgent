using System.Text.Json;
using Microsoft.Extensions.AI;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.OpenAI;

/// <summary>Separates the model's decision and source records from the requested display format.</summary>
internal static class DocumentReportFormat
{
    internal static string Render(string prefix, string text)
    {
        // Older recordings contain already formatted answers. They still go through evidence validation.
        if (!text.TrimStart().StartsWith(OBJECT_START))
        {
            return text;
        }
        try
        {
            using var json = JsonDocument.Parse(text);
            var report = json.RootElement;
            if (report.EnumerateObject().Count() == _fields.Length)
            {
                string first = Value(report, FIRST);
                string second = Value(report, SECOND);
                string result = Value(report, RESULT);
                if (result.Contains(LF))
                {
                    // Accept a duplicated display only when the two independent fields agree verbatim.
                    if (result.Split(LF) is not [var line, var left, var right] || left != first || right != second
                        || !line.StartsWith(prefix + " ", StringComparison.Ordinal)
                        || string.IsNullOrWhiteSpace(line[prefix.Length..]))
                    {
                        throw new InvalidDataException(INVALID);
                    }
                    result = line;
                }
                if (result.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    result = result[prefix.Length..].Trim();
                    if (result.Length == 0 || result.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(INVALID);
                    }
                }
                return RequestedResult.RenderReport(prefix, result, first, second);
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(INVALID, error);
        }
        throw new InvalidDataException(INVALID);
    }

    private static string Value(JsonElement report, string field)
    {
        if (!report.TryGetProperty(field, out var item) || item.ValueKind != JsonValueKind.String
            || item.GetString()?.ReplaceLineEndings(LF) is not { } value || string.IsNullOrWhiteSpace(value)
            || field != RESULT && value.Contains(LF))
        {
            throw new InvalidDataException(INVALID);
        }
        return value.Contains(LF) ? value : value.Trim();
    }

    private const char OBJECT_START = '{';
    internal const string INSTRUCTIONS = """
        For the final three-line report provide the answer value alone in result. The host adds the label.
        In first and second copy the two exact records in the order requested, including each code and all fields.
        Copy only the cell value for a spreadsheet. Omit file names, column names, addresses and formatting.
        Read the required PDF page with pdf_read_page. Use null for expected_text unless checking a literal phrase.
        """;
    private const string INVALID = "Expected an answer value and two single-line source records.";
    private const string RESULT = "result";
    private const string FIRST = "first";
    private const string SECOND = "second";
    private const string LF = "\n";
    private static readonly string[] _fields = [RESULT, FIRST, SECOND];
    internal static readonly ChatResponseFormat Schema = ChatResponseFormat.ForJsonSchema(
        JsonSerializer.SerializeToElement(new
        {
            type = "object",
            properties = _fields.ToDictionary(field => field, _ => new { type = "string" }),
            required = _fields,
            additionalProperties = false
        }), "document_report");
}
