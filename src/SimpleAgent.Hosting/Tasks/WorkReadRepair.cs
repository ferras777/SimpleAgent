namespace SimpleAgent.Hosting;

/// <summary>Checks an isolated read before its facts become inputs to a later step.</summary>
internal static class WorkReadRepair
{
    internal static string? Check(WorkItem item, WorkEvidence evidence)
    {
        if (evidence.Step < 1 || evidence.Step >= item.Steps.Length
            || WorkDocuments.Binding(item, item.Steps[evidence.Step - 1]) is not { } document
            || WorkConstraints.Read(item) is not { } constraints)
        {
            return null;
        }
        var observations = evidence.Sources.Where(source => source.Covers(document)).ToArray();
        if (!observations.SelectMany(WorkRecord.Lines).Any(line => WorkRecord.Parse(line) is not null))
        {
            return null;
        }
        if (!evidence.Structured)
        {
            return FORMAT;
        }
        if (evidence.Facts.IsEmpty)
        {
            return null;
        }
        bool Eligible(WorkFact fact) => observations.Any(source => source.Id == fact.SourceId
            && WorkRecord.Parse(fact.Quote) is not null && WorkRecord.Eligible(constraints, source, fact.Quote));

        var ids = WorkFact.References(evidence.Step).ToHashSet(StringComparer.Ordinal);
        for (int index = evidence.Step; index < item.Steps.Length; index++)
        {
            if (WorkFormula.Parse(item, item.Steps, index) is not { } formula)
            {
                continue;
            }
            foreach (var id in new[] { formula.Left, formula.Right }.Where(ids.Contains))
            {
                if (evidence.Facts.FirstOrDefault(fact => fact.Id == id) is not { } input || !Eligible(input))
                {
                    return OPERAND + id;
                }
            }
        }
        return constraints.Result == WorkResultKind.Name && !evidence.Facts.Any(Eligible) ? SELECTION : null;
    }

    internal static WorkRecordFilter? Filters(WorkItem item, string document)
    {
        if (item.PendingDraft?.Evidence is not { } rejected || WorkConstraints.Read(item) is not { } constraints)
        {
            return null;
        }
        // Only project fields already present in this reader's observation and the original question.
        var matches = rejected.Sources.Where(source => source.Covers(document))
            .SelectMany(WorkRecord.Lines).Select(WorkRecord.Parse).OfType<WorkRecord>()
            .Where(record => constraints.Mentions(record.Category) && constraints.Mentions(record.Condition))
            .Select(record => new WorkRecordFilter(record.Category, record.Condition))
            .Distinct().Take(AMBIGUOUS).ToArray();
        return matches is [var filters] ? filters : null;
    }

    internal static bool CannotRetry(WorkItem item, string reason) =>
        (reason is FORMAT or SELECTION || reason.StartsWith(OPERAND, StringComparison.Ordinal))
        && (item.Tools >= item.Limits.MaxTools || item.Limits.MaxRequests - item.Requests < RETRY_AND_REPORT);

    private const int AMBIGUOUS = 2;
    private const int RETRY_AND_REPORT = 3;
    private const string OPERAND =
        "Read this file again. The calculation needs the exact subject and condition in the row at fact ";
    private const string SELECTION =
        "No candidate meets the local category and condition. Read this file again and keep all eligible rows.";
    private const string FORMAT =
        "Read this file again. Return each complete coded row exactly once, without headers or separate cells.";
}
