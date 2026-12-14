using System.Collections.Immutable;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Models.Runs;

/// <summary>Determines the ordered set of tools permitted for the current attachment and opened documents.</summary>
internal static class ToolAvailability
{
    internal static ImmutableArray<string> Initial(Attachment? attachment, bool web, bool exportReport,
        bool allowWebDocuments)
    {
        var tools = ImmutableArray.CreateBuilder<string>();
        if (web)
        {
            tools.Add(ToolNames.WEB);
        }

        tools.Add(ToolNames.CALCULATOR);
        if (attachment is { HasText: true })
        {
            tools.Add(ToolNames.READ_FILE);
        }

        if (attachment?.Archive is not null)
        {
            tools.Add(ToolNames.ARCHIVE_LIST);
            tools.Add(ToolNames.ARCHIVE_OPEN);
        }

        if (attachment?.Audio is not null)
        {
            tools.Add(ToolNames.TRANSCRIBE_AUDIO);
        }

        if (attachment?.Json is not null)
        {
            tools.Add(ToolNames.JSON_LIST);
        }

        if (attachment?.Word is not null)
        {
            tools.Add(ToolNames.DOCX_FIND);
        }

        if (attachment?.Pdf is not null)
        {
            tools.Add(ToolNames.PDF_SEARCH);
            tools.Add(ToolNames.PDF_READ_PAGE);
        }

        if (attachment?.Image is not null)
        {
            tools.Add(ToolNames.INSPECT_IMAGE);
        }

        if (attachment?.Ocr is not null)
        {
            tools.Add(ToolNames.OCR_READ);
        }

        if (attachment is { Sheets.IsEmpty: false })
        {
            AddTables(tools);
        }

        if (exportReport)
        {
            tools.Add(ToolNames.WRITE_REPORT);
        }

        if (web && allowWebDocuments)
        {
            tools.Add(ToolNames.OPEN_DOCUMENT);
            tools.Add(ToolNames.READ_WEB_PAGE);
            tools.Add(ToolNames.INTERACT_WEB_PAGE);
            tools.Add(ToolNames.READ_ARCHIVED_PAGE);
            tools.Add(ToolNames.ENTITY_LOOKUP);
            tools.Add(ToolNames.ENTITY_PATH);
        }

        if (attachment?.CanFindEvidence == true)
        {
            tools.Add(ToolNames.EVIDENCE_FIND);
        }

        tools.Add(ToolNames.UNIT_CONVERT);
        tools.Add(ToolNames.DATE_MATH);
        return tools.ToImmutable();
    }

    internal static ImmutableArray<string> WithDocuments(ImmutableArray<string> available,
        Attachment? attachment, DocumentCatalog documents)
    {
        var tools = available.ToBuilder();
        if (!tools.Contains(ToolNames.PDF_SEARCH) && documents.HandlesFor(ToolNames.PDF_SEARCH, null).Length > 0)
        {
            tools.Add(ToolNames.PDF_SEARCH);
            tools.Add(ToolNames.PDF_READ_PAGE);
        }

        if (!tools.Contains(ToolNames.EVIDENCE_FIND) && documents.HandlesFor(ToolNames.EVIDENCE_FIND, null).Length > 0)
        {
            tools.Add(ToolNames.EVIDENCE_FIND);
        }

        if (!tools.Contains(ToolNames.JSON_LIST) && documents.HandlesFor(ToolNames.JSON_LIST, null).Length > 0)
        {
            tools.Add(ToolNames.JSON_LIST);
        }

        if (!tools.Contains(ToolNames.TABLE_LIST) && documents.HandlesFor(ToolNames.TABLE_LIST, null).Length > 0)
        {
            AddTables(tools);
        }

        if (attachment?.Archive is not null && documents.HandlesFor(ToolNames.READ_FILE, null).Length > 0)
        {
            tools.Add(ToolNames.READ_FILE);
        }

        return tools.ToImmutable();
    }

    private static void AddTables(ImmutableArray<string>.Builder tools)
    {
        tools.Add(ToolNames.TABLE_LIST);
        tools.Add(ToolNames.TABLE_READ);
        tools.Add(ToolNames.TABLE_QUERY);
        tools.Add(ToolNames.TABLE_COMPARE);
        tools.Add(ToolNames.TABLE_JOIN);
        tools.Add(ToolNames.DATA_QUERY);
    }
}
