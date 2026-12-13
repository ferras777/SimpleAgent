namespace SealBot.Answers;

/// <summary>A recipe that keeps quantities separate from the numbered method.</summary>
/// <param name="Title">Dish name.</param>
/// <param name="Ingredients">Ingredients with amounts and units.</param>
/// <param name="Steps">Preparation instructions in order.</param>
/// <param name="Info">Optional time and serving information.</param>
internal sealed record Recipe(string Title, string[] Ingredients, string[] Steps, string? Info)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && (Info is null || AnswerWidget.IsLabel(Info))
        && Ingredients is { Length: > 0 and <= MAX_INGREDIENTS } && Ingredients.All(AnswerWidget.IsLabel)
        && Steps is { Length: > 0 and <= MAX_STEPS }
        && Steps.All(step => AnswerWidget.IsSingleLine(step, MAX_STEP_LENGTH));

    internal IEnumerable<ICardRow> Rows => Ingredients.Select(item => new Ingredient(item)).Cast<ICardRow>()
        .Concat(Steps.Select((step, index) => new NumberedItem(index + 1, step)));

    private const int MAX_INGREDIENTS = 20;
    private const int MAX_STEPS = 12;
    private const int MAX_STEP_LENGTH = 240;
}

/// <summary>One ingredient, including its amount if given.</summary>
/// <param name="Text">Localized ingredient text.</param>
internal sealed record Ingredient(string Text) : ICardRow
{
    public string CopyText => "- " + Text;
}
