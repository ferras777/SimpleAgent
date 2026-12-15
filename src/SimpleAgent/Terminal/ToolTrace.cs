using SimpleAgent.Models.Measurements;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Terminal;

/// <summary>Orders tool evidence for the inspector without reading clocks or writing to the terminal.</summary>
internal static class ToolTrace
{
    internal static IEnumerable<TraceDetail> Details(ToolExecution result)
    {
        if (result.Resolution is { } resolution)
        {
            foreach (var (label, value) in resolution.Rows)
            {
                yield return new(label, value);
            }
        }

        if (result.Error is { } error)
        {
            yield return TraceDetail.Preview("Tool error", error);
            yield break;
        }

        if (result.TableSummary is { } summary)
        {
            yield return TraceDetail.Preview(result.Call.Name == ToolNames.TABLE_JOIN ? "Join" : "Table", summary);
        }

        foreach (var detail in Success(result))
        {
            yield return detail;
        }
    }

    private static IEnumerable<TraceDetail> Success(ToolExecution result) => result switch
    {
        { Query: { } query, QueryResult: { } rows } => TableTrace.Query(query, rows),
        { Comparison: { } comparison } => TableTrace.Comparison(comparison),
        { ListedArrays: { } index } => TableTrace.Arrays(index),
        { EntityPath: { } path } => path.Rows.Select(row => new TraceDetail(row.Label, row.Value)),
        { Entity: { } entity } => entity.Rows.Select(row => new TraceDetail(row.Label, row.Value)),
        { Resolution: not null } => [],
        { Conversion: { } conversion } => Conversion(conversion),
        { Time: { } time } => time.Evidence.Select(row => TraceDetail.Preview(row.Label, row.Value)),
        { Search: { } search } => DocumentTrace.Search(search),
        { Capture: { } capture } => DocumentTrace.Snapshot(capture),
        { OpenedMember: not null } => [TraceDetail.Preview("Opened", result.Output)],
        { Call.Name: ToolNames.ARCHIVE_LIST } => DocumentTrace.Entries(result.Output),
        { Call.Name: ToolNames.INTERACT_WEB_PAGE } => DocumentTrace.Page(result.Output),
        { Call.Name: ToolNames.OCR_READ } => DocumentTrace.Ocr(result.Output),
        { Call.Name: ToolNames.ASK_USER } => [TraceDetail.Preview("Result", "User reply received")],
        _ => [TraceDetail.Preview("Result", result.Output)]
    };

    private static IEnumerable<TraceDetail> Conversion(UnitConversion conversion)
    {
        foreach (string rule in conversion.Rules)
        {
            yield return TraceDetail.Preview("Unit rule", rule);
        }

        yield return TraceDetail.Preview("Converted", conversion.Equation);
    }
}
