using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Http.Statistics;

/// <summary>Reports descriptive statistics in the same unit as the inputs.</summary>
/// <param name="Count">The number of supplied values.</param>
/// <param name="Minimum">The smallest value.</param>
/// <param name="Maximum">The largest value.</param>
/// <param name="Mean">The arithmetic mean, computed at double precision.</param>
/// <param name="Median">The middle value or the midpoint of the two middle values.</param>
internal sealed record NumberSummary(int Count, double Minimum, double Maximum, double Mean, double Median);
