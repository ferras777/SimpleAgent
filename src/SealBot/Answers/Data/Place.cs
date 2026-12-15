using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>A named location with optional directions.</summary>
/// <param name="Name">Specific place or branch.</param>
/// <param name="Address">Street address including locality.</param>
/// <param name="Note">Optional landmark or entrance information.</param>
internal sealed record Place(string Name, string Address, string? Note) : ICardRow
{
    public string CopyText => $"{Name} — {Address}" + (Note is null ? string.Empty : $" · {Note}");

    internal bool IsValid => WidgetParser.IsLabel(Name)
        && WidgetParser.IsSingleLine(Address, WidgetTextLimits.ADDRESS)
        && (Note is null || WidgetParser.IsLabel(Note));
}
