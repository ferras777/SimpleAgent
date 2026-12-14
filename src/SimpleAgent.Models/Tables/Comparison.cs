using System.Globalization;

namespace SimpleAgent.Models.Tables;

/// <summary>Identifies a validated cell comparison independent of its wire spelling.</summary>
internal enum Comparison
{
    Equal,
    NotEqual,
    LessThan,
    LessThanOrEqual,
    GreaterThan,
    GreaterThanOrEqual,
    Contains
}
