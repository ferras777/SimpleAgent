using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>One labeled measurement in a comparison or time series.</summary>
/// <param name="Label">Category name.</param>
/// <param name="Value">Reported magnitude in the common unit.</param>
internal sealed record Quantity(string Label, [property: System.Text.Json.Serialization.JsonRequired] decimal Value);
