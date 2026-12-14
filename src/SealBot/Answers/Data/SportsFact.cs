using System.Windows.Automation;
using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>One supporting detail such as a venue, period score or ranking.</summary>
/// <param name="Label">Name of the detail.</param>
/// <param name="Value">Formatted value including units where applicable.</param>
internal sealed record SportsFact(string Label, string Value);
