namespace SealBot.Answers;

/// <summary>One ingredient, including its amount if given.</summary>
/// <param name="Text">Localized ingredient text.</param>
internal sealed record Ingredient(string Text) : ICardRow
{
    public string CopyText => "- " + Text;
}
