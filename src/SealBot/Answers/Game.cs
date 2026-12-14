namespace SealBot.Answers;

/// <summary>One game with a reason to play or an explanation of the rules.</summary>
/// <param name="Name">Game title.</param>
/// <param name="Description">Recommendation or rule.</param>
/// <param name="Info">Optional player count, platform or duration.</param>
internal sealed record Game(string Name, string Description, string? Info) : ICardRow
{
    public string CopyText => (Info is null ? Name : $"{Name} · {Info}") + $" — {Description}";

    internal bool IsValid => AnswerWidget.IsLabel(Name) && AnswerWidget.IsSingleLine(Description, MAX_DESCRIPTION)
        && (Info is null || AnswerWidget.IsLabel(Info));

    private const int MAX_DESCRIPTION = 360;
}
