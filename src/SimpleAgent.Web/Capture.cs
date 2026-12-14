using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>Identifies one capture selected from the archive index.</summary>
/// <param name="Replay">The exact replay address.</param>
/// <param name="Instant">The indexed capture instant.</param>
internal sealed record Capture(Uri Replay, DateTimeOffset Instant);
