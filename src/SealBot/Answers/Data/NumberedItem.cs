namespace SealBot.Answers;

/// <summary>One numbered entry in presentation order.</summary>
/// <param name="Number">One-based position.</param>
/// <param name="Text">Content of the entry.</param>
internal sealed record NumberedItem(int Number, string Text) : ICardRow
{
    internal static IEnumerable<NumberedItem> From(string[] items) =>
        items.Select((item, index) => new NumberedItem(index + 1, item));

    public string CopyText => $"{Number}. {Text}";
}
