namespace SimpleAgent.Tests;

internal sealed class NewYearClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() =>
        new DateTimeOffset(2026, 12, 31, 22, 59, 59, TimeSpan.Zero).AddSeconds(Reads++);

    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(1), "Test", "Test");

    internal int Reads { get; private set; }
}
