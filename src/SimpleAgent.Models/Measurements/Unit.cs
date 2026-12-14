using System.Collections.Frozen;
using System.Globalization;

namespace SimpleAgent.Models.Measurements;

/// <summary>Defines one unit using a common reference and an affine scale.</summary>
/// <param name="Symbol">The unit symbol accepted by the tool.</param>
/// <param name="Reference">The common unit identifying the physical dimension.</param>
/// <param name="Scale">The numerator of the unit's scale in the reference.</param>
/// <param name="Divisor">The denominator of the unit's scale in the reference.</param>
/// <param name="Zero">The value of zero reference units on this unit's scale.</param>
internal sealed record Unit(string Symbol, string Reference, decimal Scale, decimal Divisor = 1, decimal Zero = 0);
