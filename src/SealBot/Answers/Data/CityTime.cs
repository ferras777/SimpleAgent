using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls;
using SimpleAgent.Models.Time;

namespace SealBot.Answers;

/// <summary>Local calendar date and clock reading for a single city.</summary>
/// <param name="Label">City name in the language of the answer.</param>
/// <param name="Zone">Time zone used to resolve the offset.</param>
/// <param name="Value">The common instant expressed in this zone.</param>
internal sealed record CityTime(string Label, string Zone, DateTimeOffset Value)
{
    /// <summary>Gets the sortable local date, including its year.</summary>
    public string Date => Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    /// <summary>Gets the local clock reading without dropping nonzero seconds.</summary>
    public string Time => Value.ToString(Value.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture);
    /// <summary>Gets the UTC offset in effect on the specified date.</summary>
    public string Offset => Value.ToString("'UTC'zzz", CultureInfo.InvariantCulture);
}
