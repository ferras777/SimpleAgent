using Microsoft.Extensions.AI;
using System.Text.Json;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

/// <summary>Describes the PdfFunctions arguments accepted by the provider.</summary>
internal static class PdfFunctionsSchema
{
    internal static AIFunctionDeclaration Definition(string name, int? pageCount,
        DocumentHandle[]? handles = null, int? currentPage = null) => name switch
    {
        ToolNames.PDF_SEARCH => ToolSchemaMapper.Function(name,
            "Search the PDF for a literal phrase and return short matches with page numbers.",
            new { query = new { type = "string" } }, ["query"], handles),
        ToolNames.PDF_READ_PAGE => ToolSchemaMapper.Function(name,
            (pageCount.HasValue ? $"Read a passage on page 1 to {pageCount}." : "Read a numbered physical page.") +
            " Start at offset 0. Continue with next_offset if needed." +
            (currentPage is null ? string.Empty :
                $" The local PDF labels page {currentPage} current and signed. Read it directly for current records."),
            new { page = new { type = "integer" }, offset = new { type = "integer" } }, ["page", "offset"], handles),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };
}
