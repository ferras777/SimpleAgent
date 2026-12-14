using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>Represents one provider row before its URL, date and metadata have been checked.</summary>
/// <param name="Stamp">The UTC capture timestamp.</param>
/// <param name="Url">The indexed original address.</param>
/// <param name="Status">The archived response status.</param>
/// <param name="Mime">The archived content type.</param>
internal sealed record IndexRow(string? Stamp, string? Url, string? Status, string? Mime);
