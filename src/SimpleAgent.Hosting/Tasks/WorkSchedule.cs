namespace SimpleAgent.Hosting;

/// <summary>A UTC trigger for a frozen, explicitly reviewed research plan.</summary>
/// <param name="Name">Original task name.</param>
/// <param name="Due">Next scheduled occurrence.</param>
/// <param name="Frequency">Once, daily or weekly.</param>
/// <param name="Priority">Higher priority is served first.</param>
public sealed record WorkSchedule(string Name, DateTimeOffset Due, string Frequency, int Priority)
{
    internal void Validate()
    {
        WorkItem.ValidateName(Name);
        if (Frequency is not ("once" or "daily" or "weekly") || Priority is < 0 or > MAX_PRIORITY)
        {
            throw new ArgumentException("Choose once, daily or weekly and priority 0 through 9.");
        }
    }

    internal DateTimeOffset? Next(DateTimeOffset now)
    {
        if (Frequency == "once")
        {
            return null;
        }
        var period = Frequency == "weekly" ? TimeSpan.FromDays(WEEK) : TimeSpan.FromDays(1);
        return Due.AddTicks(checked(((now - Due).Ticks / period.Ticks + 1) * period.Ticks));
    }

    private const int WEEK = 7;
    private const int MAX_PRIORITY = 9;
}
