using SimpleAgent.Abstractions;

namespace SimpleAgent.Tests;

internal sealed class RecordingReportWriter : IReportWriter
{
    public string Write(string markdown)
    {
        Reports.Add(markdown);
        return "saved";
    }

    internal List<string> Reports { get; } = [];
}
