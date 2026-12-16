using System.Text.Json;
using Microsoft.Extensions.AI;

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
                return $"{prefix} {Value(report, RESULT)}\n{Value(report, FIRST)}\n{Value(report, SECOND)}";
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
            || item.GetString()?.Trim() is not { Length: > 0 } value || value.ReplaceLineEndings(LF).Contains(LF))
        {
            throw new InvalidDataException(INVALID);
        }
        return value;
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
