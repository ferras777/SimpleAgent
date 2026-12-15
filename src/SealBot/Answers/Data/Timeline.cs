using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Chronologically ordered milestones for one schedule or history.</summary>
/// <param name="Title">Name of the timeline.</param>
/// <param name="Events">Events in the original order, including simultaneous events.</param>
/// <param name="Note">Optional context, such as a limitation on the available race splits.</param>
internal sealed record Timeline(string Title, Milestone[] Events, string? Note = null) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Events is { Length: >= MIN_EVENTS and <= MAX_EVENTS }
        && (Note is null || WidgetParser.IsSingleLine(Note, MAX_NOTE_LENGTH))
        && Events.All(item => item is not null && WidgetParser.IsLabel(item.When) && WidgetParser.IsLabel(item.Label)
            && (item.Details is null || WidgetParser.IsSingleLine(item.Details, MAX_NOTE_LENGTH)));

    private const int MIN_EVENTS = 1;
    private const int MAX_EVENTS = 12;
    private const int MAX_NOTE_LENGTH = 480;
}
