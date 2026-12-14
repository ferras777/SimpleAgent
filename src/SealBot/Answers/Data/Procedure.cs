using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Short instructions where sequence matters.</summary>
/// <param name="Title">Outcome of the procedure.</param>
/// <param name="Steps">Unnumbered steps in execution order.</param>
internal sealed record Procedure(string Title, string[] Steps) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && ValidSteps(Steps);

    internal static bool ValidSteps(string[]? steps) => steps is { Length: > 0 and <= MAX_STEPS }
        && steps.All(step => WidgetParser.IsSingleLine(step, WidgetTextLimits.STEP));

    private const int MAX_STEPS = 12;
}
