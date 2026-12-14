using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>One chart row with complementary widths relative to the largest value.</summary>
/// <param name="Label">Category displayed above the bar.</param>
/// <param name="Value">Original magnitude, including decimal precision.</param>
/// <param name="Filled">Proportional width of the accent stripe.</param>
/// <param name="Empty">Unused portion of the track.</param>
internal sealed record Bar(string Label, decimal Value, GridLength Filled, GridLength Empty);
