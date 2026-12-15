using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>A trusted archive index and its raw HTML replay endpoint.</summary>
/// <param name="Index">The CDX endpoint.</param>
/// <param name="Replay">The replay URL prefix.</param>
/// <param name="Fields">The provider-specific CDX parameters.</param>
/// <param name="LineDelimited">Whether CDX emits one JSON object per line.</param>
internal sealed record ArchiveService(Uri Index, Uri Replay, string Fields, bool LineDelimited);
