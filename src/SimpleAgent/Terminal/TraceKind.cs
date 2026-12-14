using System.Text.Json.Serialization;

namespace SimpleAgent.Terminal;

/// <summary>Identifies a visible part of a run for recording and playback.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TraceKind>))]
internal enum TraceKind { Start, Stage, Detail, Answer, Summary, Completed }
