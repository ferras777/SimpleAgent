using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Http.Comparison;

/// <summary>Reports each distinct value in exactly one comparison group.</summary>
/// <param name="Shared">Values found in both inputs, using the spelling from the first list.</param>
/// <param name="OnlyLeft">Values found only in the first list.</param>
/// <param name="OnlyRight">Values found only in the second list.</param>
internal sealed record ListComparison(IReadOnlyList<string> Shared, IReadOnlyList<string> OnlyLeft,
    IReadOnlyList<string> OnlyRight);
