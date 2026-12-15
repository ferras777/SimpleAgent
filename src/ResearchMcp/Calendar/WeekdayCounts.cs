using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Calendar;

/// <summary>Reports the total days and the count for each day of the week.</summary>
/// <param name="TotalDays">The number of dates in the inclusive range.</param>
/// <param name="Monday">The number of Mondays.</param>
/// <param name="Tuesday">The number of Tuesdays.</param>
/// <param name="Wednesday">The number of Wednesdays.</param>
/// <param name="Thursday">The number of Thursdays.</param>
/// <param name="Friday">The number of Fridays.</param>
/// <param name="Saturday">The number of Saturdays.</param>
/// <param name="Sunday">The number of Sundays.</param>
internal sealed record WeekdayCounts(int TotalDays, int Monday, int Tuesday, int Wednesday, int Thursday,
    int Friday, int Saturday, int Sunday);
