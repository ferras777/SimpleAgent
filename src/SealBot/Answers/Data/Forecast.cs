using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>One reported period with an explicit temperature and its unit.</summary>
internal class Forecast
{
    internal bool IsComplete => WidgetParser.IsLabel(Period) && WidgetParser.IsLabel(Condition)
        && WidgetParser.IsLabel(Temperature) && Temperature.Any(char.IsDigit)
        && Temperature.TrimEnd()[^1] is 'C' or 'F' or 'c' or 'f' or 'С' or 'с'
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
}
