using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Describes a final unresolved task in the language of the response.</summary>
/// <param name="Title">Short summary of the missing outcome.</param>
/// <param name="Reason">Explanation of what prevented completion.</param>
/// <param name="Next">Optional action that could unblock the task.</param>
internal sealed record Unsolved(string Title, string Reason, string? Next) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && IsExplanation(Reason)
        && (Next is null || IsExplanation(Next));

    private static bool IsExplanation(string text) => !string.IsNullOrWhiteSpace(text)
        && text.Length <= MAX_EXPLANATION_LENGTH;

    private const int MAX_EXPLANATION_LENGTH = 600;
}
