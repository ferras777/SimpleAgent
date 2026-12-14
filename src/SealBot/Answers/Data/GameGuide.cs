namespace SealBot.Answers;

/// <summary>A bounded selection of games for a desktop answer.</summary>
/// <param name="Title">Context for the selection.</param>
/// <param name="Games">Recommendations in display order.</param>
internal sealed record GameGuide(string Title, Game[] Games) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Games is { Length: > 0 and <= MAX_GAMES }
        && Games.All(game => game is { IsValid: true });

    private const int MAX_GAMES = 8;
}
