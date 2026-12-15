using System.Text;
using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Logic;
using SimpleAgent.Terminal;

namespace SimpleAgent.Evaluation;

/// <summary>Contains the question, optional attachment and separately held validation label.</summary>
/// <param name="Id">The dataset task ID.</param>
/// <param name="Question">The public model input.</param>
/// <param name="File">The attachment basename in the split directory.</param>
/// <param name="Expected">The validation label, when present.</param>
/// <param name="ExpectedTools">Optional exact set of tool names for offline evaluation.</param>
/// <param name="ExpectedSequence">Optional ordered attempts including retries.</param>
/// <param name="ExpectedArguments">Optional ordered JSON objects for local calls only.</param>
/// <param name="ExpectedSources">Optional URLs required in the final response.</param>
/// <param name="ExpectedEvidence">Literal excerpts required in successful tool results.</param>
internal sealed record DatasetRow(string Id, string Question, string? File, string? Expected,
    string[]? ExpectedTools = null, string[]? ExpectedSequence = null,
    JsonElement[]? ExpectedArguments = null, string[]? ExpectedSources = null,
    string[]? ExpectedEvidence = null);
