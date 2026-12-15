using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls;
using SimpleAgent.Models.Time;

namespace SealBot.Answers;

/// <summary>A named location requested for a clock comparison.</summary>
/// <param name="Label">Name shown to the user.</param>
/// <param name="Zone">System time-zone identifier.</param>
internal sealed record City(string Label, string Zone);
