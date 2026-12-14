using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ResearchMcp.Geography;

/// <summary>Reports the distance along the great circle through the two positions.</summary>
/// <param name="Kilometers">The approximate surface distance in kilometers.</param>
internal sealed record DistanceResult(double Kilometers);
