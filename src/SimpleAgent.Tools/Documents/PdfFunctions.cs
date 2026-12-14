using System.Text.Json;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Tools;

/// <summary>Exposes bounded PDF search and page excerpts as strict Responses functions.</summary>
internal static class PdfFunctions
{
    internal static ToolExecution Execute(FunctionCall call, JsonElement args, PdfTextDocument pdf)
    {
        string output = call.Name == ToolNames.PDF_SEARCH
            ? pdf.Search(args.Required("query"))
            : pdf.ReadPage(args.GetProperty("page").GetInt32(), args.GetProperty("offset").GetInt32());
        return ToolExecution.FromPdf(call, output);
    }
}
