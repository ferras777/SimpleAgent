using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Analysis;

/// <summary>Reports the number of occurrences represented by a group.</summary>
/// <param name="Value">The spelling of the first supplied value in the group.</param>
/// <param name="Count">The number of times a matching value occurred.</param>
internal sealed record FrequencyEntry(string Value, int Count);
