using System.IO.Compression;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>Keeps the column labels and current row number of a single Word table.</summary>
internal sealed class TableIndex
{
    internal TableIndex(int number) => _number = number;

    internal WordPassage? ReadRow(TableRow row, string heading)
    {
        _rowNumber++;
        var cells = row.Descendants<TableCell>().Where(c => c.Ancestors<TableRow>().First() == row).ToArray();
        string[] values = cells.Select(c => string.Join(" ", c.Descendants<Paragraph>()
            .Where(p => p.Ancestors<TableCell>().First() == c && !p.Ancestors<Paragraph>().Any())
            .Select(DocxReader.ParagraphText).Where(s => s.Length > 0))).ToArray();
        bool regular = cells.All(c => c.TableCellProperties?.GridSpan is null &&
            c.TableCellProperties?.VerticalMerge is null && c.TableCellProperties?.HorizontalMerge is null) &&
            row.TableRowProperties?.ChildElements.Any(p => p is GridBefore or GridAfter) != true;
        if (_rowNumber == 1 && regular && values.All(v => v.Length > 0) && values.Distinct().Count() == values.Length)
        {
            _labels = values;
        }

        if (values.All(v => v.Length == 0))
        {
            return null;
        }

        var entries = _rowNumber > 1 && regular && _labels.Length == values.Length
            ? values.Select((value, i) => $"{_labels[i]} = {value}") : values;
        return new WordPassage(heading, $"Table {_number}, row {_rowNumber}", string.Join(" | ", entries));
    }

    private readonly int _number;
    private int _rowNumber;
    private string[] _labels = [];
}
