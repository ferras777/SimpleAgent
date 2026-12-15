using SimpleAgent.Models.Entities;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Models.Tools;

/// <summary>Keeps the selected entity and its supporting read together across resolution and reporting.</summary>
/// <param name="Resolution">The optional name selection decision.</param>
/// <param name="Lookup">Observed direct statements.</param>
/// <param name="Path">Observed multi-hop statements.</param>
internal sealed record EntityEvidence(EntityResolution? Resolution, EntityLookupResult? Lookup, EntityPathResult? Path)
{
    internal SourceCitation? Source => Lookup?.Source ?? Path?.Sources[0];
}
