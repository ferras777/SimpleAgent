namespace SealBot.Answers;

/// <summary>A collection of suggestions or facts in the order supplied by the answer.</summary>
/// <param name="Title">Subject of the list.</param>
/// <param name="Items">Short entries without numbering.</param>
internal sealed record ReferenceList(string Title, string[] Items) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && Items is { Length: > 0 and <= MAX_ITEMS }
        && Items.All(WidgetParser.IsLabel);

    private const int MAX_ITEMS = 15;
}
