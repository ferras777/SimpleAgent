using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Comparable quantities in the same unit, in the order provided by the assistant.</summary>
/// <param name="Title">Name and unit of the measure.</param>
/// <param name="Items">Quantities to compare.</param>
internal sealed record Comparison(string Title, Quantity[] Items) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Items is { Length: >= MIN_ITEMS and <= MAX_ITEMS }
        && Items.All(item => item is { Value: >= 0 } && WidgetParser.IsLabel(item.Label));

    private const int MIN_ITEMS = 2;
    private const int MAX_ITEMS = 10;
}
