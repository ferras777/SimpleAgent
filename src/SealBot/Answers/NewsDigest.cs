namespace SealBot.Answers;

/// <summary>A short news item with explicit attribution.</summary>
/// <param name="Date">Publication date as supplied by the source.</param>
/// <param name="Source">Publisher of this story.</param>
/// <param name="Headline">Headline in the user's language.</param>
/// <param name="Summary">Short account of what happened.</param>
internal sealed record NewsStory(string Date, string Source, string Headline, string Summary) : ICardRow
{
    public string Credit => $"{Date} · {Source}";

    public string CopyText => $"{Credit} — {Headline}{Environment.NewLine}{Summary}";

    internal bool IsValid => AnswerWidget.IsLabel(Date) && AnswerWidget.IsLabel(Source)
        && AnswerWidget.IsLabel(Headline) && AnswerWidget.IsSingleLine(Summary, MAX_SUMMARY);

    private const int MAX_SUMMARY = 360;
}

/// <summary>One or more stories in a news briefing.</summary>
/// <param name="Title">Scope of the briefing.</param>
/// <param name="Stories">Dated stories in presentation order.</param>
internal sealed record NewsDigest(string Title, NewsStory[] Stories)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && Stories is { Length: > 0 and <= MAX_STORIES }
        && Stories.All(story => story is { IsValid: true });

    private const int MAX_STORIES = 6;
}
