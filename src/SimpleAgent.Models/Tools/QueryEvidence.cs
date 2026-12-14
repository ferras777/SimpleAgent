using SimpleAgent.Models.Tables;

namespace SimpleAgent.Models.Tools;

/// <summary>Keeps a successful query paired with its observed rows.</summary>
/// <param name="Query">The statement and data sources.</param>
/// <param name="Result">The bounded rows read from these sources.</param>
internal sealed record QueryEvidence(WorksheetQuery Query, WorksheetQueryResult Result);
