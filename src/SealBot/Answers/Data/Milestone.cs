using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>A dated event with optional context.</summary>
/// <param name="When">Localized time, date or period.</param>
/// <param name="Label">What happened or is planned.</param>
/// <param name="Details">Optional additional context such as a venue.</param>
internal sealed record Milestone(string When, string Label, string? Details);
