using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SimpleAgent.Hosting;

/// <summary>Renders a final answer by inserting committed facts and generating their citations locally.</summary>
internal static class WorkTemplate
{
    internal static WorkDraft? Render(WorkItem item, string response, WorkEvidence evidence)
    {
        if (!item.Validate || evidence.Step != item.Steps.Length || !item.Evidence.Any(step => !step.Facts.IsEmpty))
        {
            return null;
        }
        try
        {
            using var json = JsonDocument.Parse(response);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != FIELD_COUNT
                || !root.TryGetProperty(FULFILLED, out var done) || done.ValueKind != JsonValueKind.True
                || !root.TryGetProperty(TEMPLATE, out var field) || field.ValueKind != JsonValueKind.String)
            {
                return null;
            }
            return Expand(item, field.GetString()!, evidence);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static WorkDraft? Expand(WorkItem item, string template, WorkEvidence evidence)
    {
        var facts = item.Evidence.SelectMany(entry => entry.Facts).ToDictionary(f => f.Id);
        var sources = item.Evidence.SelectMany(entry => entry.Sources).ToDictionary(source => source.Id);
        var answer = new StringBuilder();
        var claims = new List<WorkClaim>();
        int start = 0;
        foreach (Match match in _reference.Matches(template))
        {
            string literal = template[start..match.Index];
            if (Invalid(literal) || claims.Count == MAX_INSERTIONS
                || !facts.TryGetValue(match.Groups[1].Value, out var fact)
                || !sources.TryGetValue(fact.SourceId, out var source)
                || !source.Excerpt.Contains(fact.Quote, StringComparison.Ordinal))
            {
                return null;
            }
            answer.Append(literal).Append(fact.Quote);
            claims.Add(new WorkClaim(fact.Quote, fact.Quote, fact.SourceId));
            start = match.Index + match.Length;
        }
        string tail = template[start..];
        if (claims.Count == 0 || Invalid(tail) || answer.Length + tail.Length > WorkEngine.MAX_RESULT)
        {
            return null;
        }
        return new WorkDraft(answer.Append(tail).ToString(), evidence with
        {
            Structured = true, Fulfilled = true, Claims = [.. claims]
        }, string.Empty);
    }

    private static bool Invalid(string literal) =>
        literal.Any(c => char.IsDigit(c) || c is OPEN or CLOSE);

    internal const string FORMAT = """
        For an answer based on saved facts, prefer a JSON template instead of the claims envelope.
        Return exactly {"template":"Result: {F3.1}\n{F1.1}\n{F2.1}","fulfilled":true} using actual fact IDs.
        Each placeholder inserts the full saved quote and its citation. Include the required source rows,
        use the calculated fact for the result, and put no digits outside placeholders.
        Use wording and line breaks requested by the user. If blocked or missing facts use the regular envelope.

        """;
    private const int FIELD_COUNT = 2;
    private const int MAX_INSERTIONS = 16;
    private const char OPEN = '{';
    private const char CLOSE = '}';
    private const string FULFILLED = "fulfilled";
    private const string TEMPLATE = "template";
    private static readonly Regex _reference = new(@"\{(F[1-8]\.[1-8])\}", RegexOptions.NonBacktracking);
}
