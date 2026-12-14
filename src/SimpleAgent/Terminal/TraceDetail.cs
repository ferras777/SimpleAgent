using SimpleAgent.Hosting;

namespace SimpleAgent.Terminal;

/// <summary>A terminal detail ready for timestamping, recording and display.</summary>
/// <param name="Label">The name shown beside the value.</param>
/// <param name="Text">The full evidence value or a bounded single-line preview.</param>
internal readonly record struct TraceDetail(string Label, string Text)
{
    internal static TraceDetail Preview(string label, string value)
    {
        string line = InteractionText.Clean(value).Replace(LINE_FEED, ' ').Trim();
        return new(label, line.Length <= PREVIEW_WIDTH ? line : line[..PREVIEW_WIDTH] + "…");
    }

    private const int PREVIEW_WIDTH = 180;
    private const char LINE_FEED = '\n';
}
