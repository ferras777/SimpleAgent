using System.Collections.Immutable;

namespace SimpleAgent.Models.Tables;

/// <summary>A range of cells exposed as a single SQL table, including a header row.</summary>
/// <param name="Sheet">The opened worksheet.</param>
/// <param name="Range">The selected cells.</param>
/// <param name="Origin">The document, worksheet and range shown as evidence.</param>
public sealed record QuerySource(TableSheet Sheet, CellRange Range, string Origin);
