namespace SealBot.Answers;

/// <summary>A recipe that keeps quantities separate from the numbered method.</summary>
/// <param name="Title">Dish name.</param>
/// <param name="Ingredients">Ingredients with amounts and units.</param>
/// <param name="Steps">Preparation instructions in order.</param>
/// <param name="Info">Optional time and serving information.</param>
internal sealed record Recipe(string Title, string[] Ingredients, string[] Steps, string? Info) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && (Info is null || WidgetParser.IsLabel(Info))
        && Ingredients is { Length: > 0 and <= MAX_INGREDIENTS } && Ingredients.All(WidgetParser.IsLabel)
        && Procedure.ValidSteps(Steps);

    internal IEnumerable<ICardRow> Rows => Ingredients.Select(item => new Ingredient(item)).Cast<ICardRow>()
        .Concat(NumberedItem.From(Steps));

    private const int MAX_INGREDIENTS = 20;
}
