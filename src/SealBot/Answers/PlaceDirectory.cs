namespace SealBot.Answers;

/// <summary>A named location with optional directions.</summary>
/// <param name="Name">Specific place or branch.</param>
/// <param name="Address">Street address including locality.</param>
/// <param name="Note">Optional landmark or entrance information.</param>
internal sealed record Place(string Name, string Address, string? Note) : ICardRow
{
    public string CopyText => $"{Name} — {Address}" + (Note is null ? string.Empty : $" · {Note}");

    internal bool IsValid => AnswerWidget.IsLabel(Name) && AnswerWidget.IsSingleLine(Address, MAX_ADDRESS)
        && (Note is null || AnswerWidget.IsLabel(Note));

    internal const int MAX_ADDRESS = 240;
}

/// <summary>Locations relevant to the question, preserving distinct branches.</summary>
/// <param name="Title">Shared category or locality.</param>
/// <param name="Places">Places with known addresses.</param>
internal sealed record PlaceDirectory(string Title, Place[] Places)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && Places is { Length: > 0 and <= MAX_PLACES }
        && Places.All(place => place is { IsValid: true });

    private const int MAX_PLACES = 8;
}
