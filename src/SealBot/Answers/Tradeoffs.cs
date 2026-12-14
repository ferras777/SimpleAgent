using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Two localized lists of distinct arguments for a decision.</summary>
/// <param name="Title">Subject of the decision.</param>
/// <param name="ProsTitle">Localized heading for the benefits.</param>
/// <param name="Pros">Reasons in favor.</param>
/// <param name="ConsTitle">Localized heading for the drawbacks.</param>
/// <param name="Cons">Reasons against.</param>
internal sealed record Tradeoffs(string Title, string ProsTitle, string[] Pros, string ConsTitle, string[] Cons)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && ValidColumn(ProsTitle, Pros)
        && ValidColumn(ConsTitle, Cons);

    private static bool ValidColumn(string heading, string[] items) =>
        AnswerWidget.IsLabel(heading) && items is { Length: > 0 and <= MAX_POINTS } && items.All(AnswerWidget.IsLabel);

    private const int MAX_POINTS = 6;
}
