using System.Text.Json;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Measurements;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Tools;

/// <summary>Holds the selected document and argument object for a single synchronous tool invocation.</summary>
/// <param name="Call">The originating function call.</param>
/// <param name="Arguments">The decoded object, valid only during dispatch.</param>
/// <param name="File">The resolved attachment.</param>
/// <param name="Catalog">The documents visible at the start of this turn.</param>
/// <param name="Token">Cancels work on the selected document.</param>
internal readonly record struct ToolInput(FunctionCall Call, JsonElement Arguments, Attachment? File,
    DocumentCatalog? Catalog, CancellationToken Token);
