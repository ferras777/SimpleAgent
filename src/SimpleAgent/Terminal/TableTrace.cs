using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tables;

namespace SimpleAgent.Terminal;

/// <summary>Formats observed query rows, record arrays and ranked changes for the inspector.</summary>
internal static class TableTrace
{
    internal static IEnumerable<TraceDetail> Query(WorksheetQuery query, WorksheetQueryResult rows)
    {
        for (int index = 0; index < query.Sources.Length; index++)
        {
            yield return new($"Input t{index + 1}", query.Sources[index].Origin);
        }

        yield return new("SQL", query.Sql);
        yield return new("Columns", string.Join(COLUMN_SEPARATOR, rows.Columns));
        foreach (var row in rows.Rows)
        {
            yield return new("Row", string.Join(COLUMN_SEPARATOR, row.Select(cell => cell ?? "NULL")));
        }

        string more = rows.Truncated ? " · more rows available" : string.Empty;
        yield return TraceDetail.Preview("Rows", $"{rows.Rows.Length} returned{more}");
    }

    internal static IEnumerable<TraceDetail> Arrays(JsonRecordIndex index)
    {
        foreach (var sheet in index.Arrays)
        {
            int count = sheet.Rows - 1;
            string unit = count == 1 ? "record" : "records";
            yield return TraceDetail.Preview("Array", $"{sheet.Name} · {count} {unit}");
            var names = Enumerable.Range(1, sheet.Columns).Select(column => sheet.At(1, column));
            yield return TraceDetail.Preview("Fields", string.Join(COLUMN_SEPARATOR, names));
        }
    }

    internal static IEnumerable<TraceDetail> Comparison(TableComparison comparison)
    {
        yield return TraceDetail.Preview("Join", $"{comparison.Matched} matched · {comparison.LeftOnly} left only · " +
            $"{comparison.RightOnly} right only · {comparison.Undefined} undefined");
        int rank = 0;
        string unit = comparison.Percentage ? "%" : string.Empty;
        foreach (var row in comparison.Rows)
        {
            string cells = FormattableString.Invariant(
                $"{row.LeftCell} = {row.Before:G29} → {row.RightCell} = {row.After:G29}");
            string evidence = FormattableString.Invariant($"{row.Key} · {cells} · change {row.Change:G6}{unit}");
            yield return TraceDetail.Preview($"Rank {++rank}", evidence);
        }
    }

    private const string COLUMN_SEPARATOR = " | ";
}
