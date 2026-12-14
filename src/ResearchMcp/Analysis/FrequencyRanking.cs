using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Analysis;

/// <summary>Reports the full input counts and the requested portion of the ranking.</summary>
/// <param name="TotalCount">The number of supplied values before grouping.</param>
/// <param name="DistinctCount">The number of groups before applying the output limit.</param>
/// <param name="Entries">The most frequent values in rank order.</param>
internal sealed record FrequencyRanking(int TotalCount, int DistinctCount, IReadOnlyList<FrequencyEntry> Entries);
