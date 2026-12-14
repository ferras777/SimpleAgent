namespace SealBot.Performance;

/// <summary>Work performed by the dispatcher during a single leg of the route.</summary>
/// <param name="Timing">Latency distribution and live memory after the leg.</param>
/// <param name="Documents">Newly loaded answer documents.</param>
/// <param name="Checklists">Newly loaded checklist documents included in the count.</param>
/// <param name="AllocatedBytes">Bytes allocated on the UI thread during the scroll steps.</param>
/// <param name="TotalMs">Combined latency of all steps.</param>
internal sealed record ScrollSample(Measurement Timing, int Documents, int Checklists, long AllocatedBytes,
    double TotalMs);
