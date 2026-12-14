namespace SimpleAgent.Models.Runs;

/// <summary>Reserves limited OCR and remote reads before starting the corresponding operation.</summary>
internal sealed class ReadBudget
{
    /// <summary>Reserves a local OCR attempt before rendering or recognizing a page.</summary>
    internal bool TryReadOcr() => Interlocked.Increment(ref _ocrReads) <= MAX_OCR_READS;

    /// <summary>Reserves one Wikidata search or relation lookup for this task.</summary>
    internal bool TryLookupEntity() => Interlocked.Increment(ref _entityLookups) <= MAX_LOOKUPS;

    /// <summary>Reserves one HTML fetch before sending the request.</summary>
    internal bool TryReadPage() => Interlocked.Increment(ref _pageReads) <= MAX_PAGE_READS;

    private const int MAX_LOOKUPS = 8;
    private int _entityLookups;
    private const int MAX_PAGE_READS = 3;
    private const int MAX_OCR_READS = 2;
    private int _ocrReads;
    private int _pageReads;
}
