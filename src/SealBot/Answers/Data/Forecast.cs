using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>One reported period with an explicit temperature and its unit.</summary>
internal class Forecast
{
    internal bool IsComplete => WidgetParser.IsLabel(Period) && WidgetParser.IsLabel(Condition)
        && WidgetParser.IsLabel(Temperature) && Temperature.Any(char.IsDigit)
        && TEMPERATURE_UNIT_SUFFIXES.Contains(Temperature.TrimEnd()[^1])
        && (Details is null || WidgetParser.IsSingleLine(Details, MAX_DETAILS_LENGTH));

    /// <summary>Gets the local date or time represented by this reading.</summary>
    public required string Period { get; init; }
    /// <summary>Gets the temperature or range with its unit.</summary>
    public required string Temperature { get; init; }
    /// <summary>Gets the localized description of conditions.</summary>
    public required string Condition { get; init; }
    /// <summary>Gets supporting observations such as wind or precipitation.</summary>
    public string? Details { get; init; }

    private const int MAX_DETAILS_LENGTH = 240;
    private const string TEMPERATURE_UNIT_SUFFIXES = "CFcf\u0421\u0441"; // Also accepts Cyrillic С and с.
}
