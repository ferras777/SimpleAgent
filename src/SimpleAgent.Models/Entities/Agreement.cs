using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace SimpleAgent.Models.Entities;

/// <summary>Agreement between the supplied name and observed disambiguating metadata.</summary>
internal enum Agreement { Excluded, Possible, Confirmed }
