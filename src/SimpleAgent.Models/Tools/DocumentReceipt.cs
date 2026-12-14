using System.Globalization;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Models.Tools;

/// <summary>Formats the available readers and time-stamped evidence for document tool results.</summary>
internal static class DocumentReceipt
{
    internal static string Describe(Attachment file)
    {
        string reader = file.Json is { } json ? $"JSON · {json.Arrays.Length} record array(s) · use json_list" :
            !file.Sheets.IsEmpty ? $"sheets: {string.Join(", ", file.Sheets.Select(sheet => sheet.Name))}"
            : file.Pdf is { } pdf ? $"{pdf.PageCount} PDF page(s)" : "text for read_file";
        if (file.CanFindEvidence)
        {
            reader += " · evidence_find searches this and other opened text sources in one call";
        }

        return reader;
    }

    internal static string Describe(ArchivedPage capture)
    {
        string timestamp = capture.Captured.ToString("u", CultureInfo.InvariantCulture);
        return $"Captured {timestamp}\nOriginal: {capture.Original}\nSnapshot: {capture.Page.Source.Url}" +
            $"\n{capture.Page.Text}";
    }
}
