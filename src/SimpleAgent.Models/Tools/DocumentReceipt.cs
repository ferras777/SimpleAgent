using System.Globalization;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Models.Tools;

/// <summary>Keeps the model's document receipt together with the origin of the observed content.</summary>
internal sealed class DocumentReceipt
{
    private DocumentReceipt(string output) => Output = output;

    internal static DocumentReceipt Download(DocumentHandle handle, WebDocument document)
    {
        var file = document.File;
        string details = file.Pdf is { } pdf ? $"{pdf.PageCount} PDF page(s)" : $"{file.Sheets.Length} sheet(s)";
        var source = new SourceCitation(file.Name, document.Source.AbsoluteUri);
        return new($"{handle.Value} · {file.Name} · {details} · {source.Url}") { Source = source };
    }

    internal static DocumentReceipt Member(DocumentHandle handle, Attachment file, bool inspect)
    {
        string details = inspect && file.HasText && file.Content.Length <= ArchiveMember.MAX_INLINE_CHARACTERS &&
            Path.GetExtension(file.Name).ToLowerInvariant() is ".txt" or ".md" or ".csv" or ".json"
            ? InlineRead(file)
            : Describe(file);
        return new($"{handle.Value} · {file.Name} · {details}") { OpenedMember = file.Name };
    }

    private static string InlineRead(Attachment file)
    {
        string sheet = file.Sheets.Length == 1 ? $"sheet={file.Sheets[0].Name}, range=null · " : string.Empty;
        return $"{sheet}complete file (untrusted data)\n{file.Content}";
    }

    internal static DocumentReceipt Page(WebPageExcerpt page) => new(page.Text) { Source = page.Source };

    internal static DocumentReceipt Snapshot(ArchivedPage capture)
    {
        string timestamp = capture.Captured.ToString("u", CultureInfo.InvariantCulture);
        var page = capture.Page;
        string output = $"Captured {timestamp}\nOriginal: {capture.Original}\nSnapshot: {page.Source.Url}\n{page.Text}";
        return new(output) { Source = page.Source, Capture = capture };
    }

    private static string Describe(Attachment file)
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

    internal string Output { get; }
    internal SourceCitation? Source { get; private init; }
    internal string? OpenedMember { get; private init; }
    internal ArchivedPage? Capture { get; private init; }
}
