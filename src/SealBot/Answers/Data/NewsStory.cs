using SimpleAgent.Models.Runs;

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

    internal bool IsValid => WidgetParser.IsLabel(Date) && WidgetParser.IsLabel(Source)
        && WidgetParser.IsLabel(Headline)
        && WidgetParser.IsSingleLine(Summary, WidgetTextLimits.NEWS_SUMMARY);
}
