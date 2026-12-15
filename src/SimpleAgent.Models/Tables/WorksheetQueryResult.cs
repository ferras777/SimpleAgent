using System.Collections.Immutable;

namespace SimpleAgent.Models.Tables;

/// <summary>The projected column names and observed rows of a worksheet query.</summary>
/// <param name="Columns">The ordered result column names.</param>
/// <param name="Rows">The displayed values, retaining SQL nulls.</param>
/// <param name="Truncated">Whether at least one further result row existed.</param>
public sealed record WorksheetQueryResult(ImmutableArray<string> Columns, ImmutableArray<ImmutableArray<string?>> Rows,
    bool Truncated);
