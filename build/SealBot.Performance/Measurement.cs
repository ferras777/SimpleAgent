using System.Diagnostics;

namespace SealBot.Performance;

/// <summary>Operation timings and the process footprint after a checkpoint.</summary>
/// <param name="Phase">The operation sampled.</param>
/// <param name="Turns">Number of completed question and answer pairs in the transcript.</param>
/// <param name="Samples">Number of operations timed since the previous checkpoint.</param>
/// <param name="MedianMs">Median duration in milliseconds, or null for a memory-only checkpoint.</param>
/// <param name="P95Ms">Nearest-rank 95th percentile in milliseconds.</param>
/// <param name="ManagedMiB">Live managed memory after a full collection.</param>
/// <param name="PrivateMiB">Private committed process memory after collection.</param>
/// <param name="WorkingSetMiB">Resident process memory after collection.</param>
/// <param name="Containers">Number of realized top-level transcript items.</param>
internal sealed record Measurement(string Phase, int Turns, int Samples, double? MedianMs, double? P95Ms,
    double ManagedMiB, double PrivateMiB, double WorkingSetMiB, int Containers)
{
    internal static Measurement Capture(Process process, string phase, List<double> samples,
        int turns = 0, int realized = 0)
    {
        samples.Sort();
        int middle = samples.Count / MEDIAN_DIVISOR;
        double? median = samples.Count == 0 ? null
            : (samples[middle] + samples[(samples.Count - 1) / MEDIAN_DIVISOR]) / MEDIAN_DIVISOR;
        int rank = (int)Math.Ceiling(samples.Count * P95);
        long managed = GC.GetTotalMemory(forceFullCollection: true);
        process.Refresh();
        return new Measurement(phase, turns, samples.Count, median, samples.Count > 1 ? samples[rank - 1] : null,
            managed / MIB, process.PrivateMemorySize64 / MIB, process.WorkingSet64 / MIB, realized);
    }

    private const int MEDIAN_DIVISOR = 2;
    private const double P95 = 0.95;
    private const double MIB = 1024 * 1024;
}
