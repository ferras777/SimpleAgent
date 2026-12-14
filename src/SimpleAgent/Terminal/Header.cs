using System.Text;
using System.Text.Json;
using SimpleAgent.Storage;

namespace SimpleAgent.Terminal;

/// <summary>Identifies the recording schema before the first event.</summary>
/// <param name="Format">The application-specific file format.</param>
/// <param name="Version">The event schema version.</param>
internal sealed record Header(string Format, int Version);
