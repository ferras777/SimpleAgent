namespace SealBot.Answers;

/// <summary>One regular or exceptional period, preserving breaks and closure notices.</summary>
/// <param name="Day">Day range, weekday or exact date.</param>
/// <param name="Time">Local opening intervals or an explicit closure.</param>
internal sealed record HoursRow(string Day, string Time) : ICardRow
{
    public string CopyText => $"{Day} · {Time}";
}
