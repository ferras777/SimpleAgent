using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Weather for a named location with optional details and later periods.</summary>
internal sealed class Weather : Forecast, IWidgetData
{
    internal bool IsValid => IsComplete && WidgetParser.IsLabel(Location)
        && (Days is null || Days.Length <= MAX_DAYS && Days.All(day => day is { IsComplete: true }));

    /// <summary>Gets the location used to obtain this forecast.</summary>
    public required string Location { get; init; }
    /// <summary>Gets additional periods in forecast order.</summary>
    public Forecast[]? Days { get; init; }

    private const int MAX_DAYS = 7;
}
