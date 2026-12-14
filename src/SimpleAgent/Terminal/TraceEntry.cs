using System.Text.Json.Serialization;

namespace SimpleAgent.Terminal;

/// <summary>A versioned recording's visible console event with its original elapsed time.</summary>
/// <param name="Kind">The role of this event in the inspector.</param>
/// <param name="Milliseconds">The elapsed time since the recorded run began.</param>
/// <param name="Label">The observed tool, stage, source or model name.</param>
/// <param name="Text">The display content, including bounded previews for tool arguments and results.</param>
internal sealed record TraceEntry(TraceKind Kind, long Milliseconds, string Label, string Text);
