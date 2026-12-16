using System.Collections.Immutable;

namespace SimpleAgent.Hosting;

/// <summary>A bounded view of worksheet structure for planning.</summary>
/// <param name="Position">One-based worksheet index.</param>
/// <param name="Name">Recognized or requested sheet name, if available.</param>
/// <param name="Rows">Physical row count.</param>
/// <param name="Columns">Sampled column types and selected headers.</param>
internal sealed record WorkSheet(int Position, string? Name, int Rows, ImmutableArray<WorkColumn> Columns);
