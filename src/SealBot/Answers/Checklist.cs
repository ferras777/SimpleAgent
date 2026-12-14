using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>A bounded list of actions the user can check off.</summary>
/// <param name="Title">Goal of the list.</param>
/// <param name="Items">Pending tasks in display order.</param>
internal sealed record Checklist(string Title, string[] Items)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && Items is { Length: > 0 and <= MAX_TASKS }
        && Items.All(AnswerWidget.IsLabel);

    private const int MAX_TASKS = 15;
}
