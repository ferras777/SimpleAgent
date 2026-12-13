namespace SealBot.Answers;

/// <summary>One regular or exceptional period, preserving breaks and closure notices.</summary>
/// <param name="Day">Day range, weekday or exact date.</param>
/// <param name="Time">Local opening intervals or an explicit closure.</param>
internal sealed record HoursRow(string Day, string Time) : ICardRow
{
    public string CopyText => $"{Day} · {Time}";
}

/// <summary>Local opening times for a single branch.</summary>
/// <param name="Title">Name of the branch.</param>
/// <param name="Schedule">Regular hours and dated exceptions.</param>
/// <param name="Address">Optional street address to distinguish branches.</param>
internal sealed record OpeningHours(string Title, HoursRow[] Schedule, string? Address)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title)
        && (Address is null || AnswerWidget.IsSingleLine(Address, Place.MAX_ADDRESS))
        && Schedule is { Length: > 0 and <= MAX_PERIODS }
        && Schedule.All(row => row is not null && AnswerWidget.IsLabel(row.Day) && AnswerWidget.IsLabel(row.Time));

    private const int MAX_PERIODS = 14;
}
