using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>A bounded list of actions the user can check off.</summary>
/// <param name="Title">Goal of the list.</param>
/// <param name="Items">Pending tasks in display order.</param>
internal sealed record Checklist(string Title, string[] Items) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Items is { Length: > 0 and <= MAX_TASKS }
        && Items.All(WidgetParser.IsLabel);

    private const int MAX_TASKS = 15;
}
