using System.Text.Json.Serialization;

namespace SimpleAgent.Terminal;

/// <summary>Distinguishes a live task, the bundled demo, and playback of an earlier task.</summary>
internal enum TraceMode { Live, Demo, Playback }
