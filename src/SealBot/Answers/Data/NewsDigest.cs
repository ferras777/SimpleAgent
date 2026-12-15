namespace SealBot.Answers;

/// <summary>One or more stories in a news briefing.</summary>
/// <param name="Title">Scope of the briefing.</param>
/// <param name="Stories">Dated stories in presentation order.</param>
internal sealed record NewsDigest(string Title, NewsStory[] Stories) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Stories is { Length: > 0 and <= MAX_STORIES }
        && Stories.All(story => story is { IsValid: true });

    private const int MAX_STORIES = 6;
}
