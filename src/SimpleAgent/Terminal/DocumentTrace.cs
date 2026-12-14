using System.Globalization;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Terminal;

/// <summary>Formats source passages, archive entries and document reader details for the inspector.</summary>
internal static class DocumentTrace
{
    internal static IEnumerable<TraceDetail> Search(EvidenceSearchResult search)
    {
        yield return TraceDetail.Preview("Matches", search.Summary);
        foreach (var hit in search.Hits)
        {
            yield return new("Source", hit.Citation);
            yield return new("Quote", hit.Quote);
        }
    }

    internal static IEnumerable<TraceDetail> Snapshot(ArchivedPage capture)
    {
        yield return TraceDetail.Preview("Snapshot", capture.Captured.ToString("u", CultureInfo.InvariantCulture));
        foreach (string line in capture.Page.Text.Split(LINE_FEED, StringSplitOptions.RemoveEmptyEntries))
        {
            yield return TraceDetail.Preview("Evidence", line);
        }
    }

    internal static IEnumerable<TraceDetail> Entries(string listing) =>
        listing.Split(LINE_FEED).Select(entry => TraceDetail.Preview("ZIP entry", entry));

    internal static IEnumerable<TraceDetail> Page(string output)
    {
        foreach (string line in output.Split(LINE_FEED, StringSplitOptions.TrimEntries))
        {
            string[] parts = line.Split(" · ", LABEL_AND_VALUE, StringSplitOptions.None);
            yield return TraceDetail.Preview(parts.Length > 1 ? parts[0] : "Page", parts[^1]);
        }
    }

    internal static IEnumerable<TraceDetail> Ocr(string output)
    {
        string[] lines = output.Split(LINE_FEED);
        yield return TraceDetail.Preview("OCR", lines[0]);
        foreach (string line in lines.Skip(1))
        {
            yield return TraceDetail.Preview("Evidence", line);
        }
    }

    private const int LABEL_AND_VALUE = 2;
    private const char LINE_FEED = '\n';
}
