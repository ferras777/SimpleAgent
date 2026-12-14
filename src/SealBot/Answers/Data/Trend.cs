using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SealBot.Answers;

/// <summary>One evenly spaced series in the order supplied by the answer.</summary>
/// <param name="Title">Name and common unit of the measurement.</param>
/// <param name="Items">Periods and their signed values.</param>
internal sealed record Trend(string Title, Quantity[] Items) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Items is { Length: >= MIN_POINTS and <= MAX_POINTS }
        && Items.All(item => item is not null && WidgetParser.IsLabel(item.Label));

    private const int MIN_POINTS = 2;
    private const int MAX_POINTS = 8;
}
