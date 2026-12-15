using System.Collections.Immutable;
using System.Text.Json;

namespace SimpleAgent.Hosting;

/// <summary>A verbatim passage linked to the source actually read during a bound lookup.</summary>
/// <param name="Id">Stable fact reference assigned in plan order.</param>
/// <param name="SourceId">Identifier of the matching tool observation.</param>
/// <param name="Quote">Literal text found in that observation.</param>
public sealed record WorkFact(string Id, string SourceId, string Quote)
{
    internal static string Reference(int step, int ordinal) => FormattableString.Invariant($"F{step}.{ordinal}");

    internal static IEnumerable<string> References(int step) =>
        Enumerable.Range(1, MAX_FACTS).Select(ordinal => Reference(step, ordinal));

    internal static ImmutableArray<WorkFact> Extract(string answer, WorkEvidence evidence, string document)
    {
        try
        {
            using var json = JsonDocument.Parse(answer);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1
                || !root.TryGetProperty(FACTS, out var rows) || rows.ValueKind != JsonValueKind.Array
                || rows.GetArrayLength() is 0 or > MAX_FACTS)
            {
                return [];
            }
            var facts = ImmutableArray.CreateBuilder<WorkFact>();
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.String || row.GetString() is not { } quote
                    || string.IsNullOrWhiteSpace(quote) || facts.Any(f => f.Quote == quote))
                {
                    return [];
                }
                var matches = evidence.Sources.Where(source => source.Covers(document)
                    && source.Excerpt.Contains(quote, StringComparison.Ordinal)).ToArray();
                if (matches.Length != 1)
                {
                    return [];
                }
                string id = Reference(evidence.Step, facts.Count + 1);
                facts.Add(new WorkFact(id, matches[0].Id, quote));
            }
            return facts.ToImmutable();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    internal const string FORMAT = """
        Extract evidence for current only. Read the bound file. For a discovery read use null for expected_text.
        Return only {"facts":["exact decisive line"]} with up to eight distinct verbatim passages copied from the
        first 1024 characters of a successful read. Include the label, value and unit together. Avoid guesses,
        commentary, calculations and conclusions about other files. Return just the requested rows.
        When a numeric row has a measure label matching the question, preserve the entire row and its label.
        For a name that must meet conditions across files, keep every locally eligible candidate row.
        Use the header to identify the requested field. Return data rows without the header.
        Put the decisive row first. Exclude alternatives, subtotals and unrelated rows unless requested.
        The host builds the step answer from the facts.
        If blocked, use {"answer":"reason","claims":[],"questions":["decision needed"],"conflicts":[],"assumptions":[]}.
        Use questions only for a user decision. Report conflicting evidence in conflicts with questions empty.
        """;
    private const int MAX_FACTS = 8;
    private const string FACTS = "facts";
}
