namespace SealBot.Answers;

/// <summary>Locations relevant to the question, preserving distinct branches.</summary>
/// <param name="Title">Shared category or locality.</param>
/// <param name="Places">Places with known addresses.</param>
internal sealed record PlaceDirectory(string Title, Place[] Places) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Places is { Length: > 0 and <= MAX_PLACES }
        && Places.All(place => place is { IsValid: true });

    private const int MAX_PLACES = 8;
}
