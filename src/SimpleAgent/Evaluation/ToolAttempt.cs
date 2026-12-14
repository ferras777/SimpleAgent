using SimpleAgent.Abstractions;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Evaluation;

/// <summary>Describes a tool execution visible to the evaluation without retaining its input or output.</summary>
/// <param name="Turn">The one-based model turn.</param>
/// <param name="Name">The tool identifier.</param>
/// <param name="Source">The local process or hosted provider.</param>
/// <param name="Status">The observed execution status.</param>
/// <param name="Error">The local failure message when available.</param>
internal sealed record ToolAttempt(int Turn, string Name, string Source, string Status, string? Error);
