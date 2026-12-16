using SimpleAgent.Models.Tools;

namespace SimpleAgent.Models.Runs;

/// <summary>A complete observed record restricted to its original file.</summary>
/// <param name="Document">Name of the source attachment.</param>
/// <param name="Text">Exact record including the identifier.</param>
/// <param name="Record">Parsed fields used for selection.</param>
internal sealed record RecordCitation(string Document, string Text, CodedRecord Record)
{
    internal bool Matches(string line, RunResult draft)
    {
        if (line == Text || line == Text[(Text.IndexOf(PIPE) + 1)..].TrimStart())
        {
            return true;
        }
        int split = line.IndexOf(PIPE);
        if (split <= 0)
        {
            return false;
        }
        string address = line[..split].TrimEnd();
        bool duplicate = line == $"{Text} | {Text}";
        bool addressed = line[(split + 1)..].TrimStart() == Text;
        return draft.Executions.Any(read => read.Error is null && read.DocumentName == Document
            && read.Call.Name == ToolNames.TABLE_READ
            && (duplicate && read.Cells.Contains(Text)
                || addressed && read.AddressedCells.TryGetValue(address, out var value) && value == Text));
    }

    private const char PIPE = '|';
}
