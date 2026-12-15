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
internal sealed record DatasetRow(string Id, string Question, string? File, string? Expected,
    string[]? ExpectedTools = null);
