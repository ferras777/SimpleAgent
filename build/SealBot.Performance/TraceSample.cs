namespace SealBot.Performance;

/// <summary>Latency and allocation counters for a single log size.</summary>
/// <param name="Events">Number of trace-only events added in Activity mode.</param>
/// <param name="HiddenMs">Elapsed time for the hidden batch.</param>
/// <param name="Notifications">Log property notifications during the hidden batch.</param>
/// <param name="ShowMs">Time to display the log.</param>
/// <param name="BurstMs">Time to append a burst to the visible log.</param>
/// <param name="BurstBytes">UI thread allocations during the visible burst.</param>
/// <param name="HideMs">Time to switch to Answer mode.</param>
internal sealed record TraceSample(int Events, double HiddenMs, int Notifications, double ShowMs,
    double BurstMs, long BurstBytes, double HideMs);
