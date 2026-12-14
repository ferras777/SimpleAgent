using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Reported calculation with the original input and an optional explanation.</summary>
/// <param name="Label">Input expression or quantity.</param>
/// <param name="Value">Formatted result including units.</param>
/// <param name="Details">Optional formula or precision note.</param>
internal sealed record Calculation(string Label, string Value, string? Details) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Label) && WidgetParser.IsLabel(Value)
        && (Details is null || WidgetParser.IsLabel(Details));
}
