using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Local opening times for a single branch.</summary>
/// <param name="Title">Name of the branch.</param>
/// <param name="Schedule">Regular hours and dated exceptions.</param>
/// <param name="Address">Optional street address to distinguish branches.</param>
internal sealed record OpeningHours(string Title, HoursRow[] Schedule, string? Address) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title)
        && (Address is null || WidgetParser.IsSingleLine(Address, WidgetTextLimits.ADDRESS))
        && Schedule is { Length: > 0 and <= MAX_PERIODS }
        && Schedule.All(row => row is not null && WidgetParser.IsLabel(row.Day) && WidgetParser.IsLabel(row.Time));

    private const int MAX_PERIODS = 14;
}
