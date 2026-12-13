namespace SealBot.Answers;

/// <summary>A collection of suggestions or facts in the order supplied by the answer.</summary>
/// <param name="Title">Subject of the list.</param>
/// <param name="Items">Short entries without numbering.</param>
internal sealed record ReferenceList(string Title, string[] Items)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && Items is { Length: > 0 and <= MAX_ITEMS }
        && Items.All(AnswerWidget.IsLabel);

    private const int MAX_ITEMS = 15;
}

/// <summary>One numbered entry in presentation order.</summary>
/// <param name="Number">One-based position.</param>
/// <param name="Text">Content of the entry.</param>
internal sealed record NumberedItem(int Number, string Text) : ICardRow
{
    internal static IEnumerable<NumberedItem> From(string[] items) =>
        items.Select((item, index) => new NumberedItem(index + 1, item));

    public string CopyText => $"{Number}. {Text}";
}
