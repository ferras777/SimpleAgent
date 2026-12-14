using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Sports information that can be shown with or without a score.</summary>
/// <param name="Sport">Sport or discipline shown above the title.</param>
/// <param name="Title">Participants, event or topic of the question.</param>
/// <param name="Summary">Short answer or context for the result.</param>
/// <param name="Result">Optional score, time or measurement with its original formatting.</param>
/// <param name="Facts">Optional supporting details in display order.</param>
internal sealed record SportsBrief(string Sport, string Title, string Summary, string? Result,
    SportsFact[]? Facts) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Sport) && WidgetParser.IsLabel(Title)
        && WidgetParser.IsSingleLine(Summary, WidgetTextLimits.SPORTS_SUMMARY)
        && (Result is null || WidgetParser.IsSingleLine(Result, WidgetTextLimits.SPORTS_RESULT))
        && (Facts is null || Facts.Length <= MAX_FACTS && Facts.All(fact =>
            fact is not null && WidgetParser.IsLabel(fact.Label) && WidgetParser.IsLabel(fact.Value)));

    private const int MAX_FACTS = 6;
}
