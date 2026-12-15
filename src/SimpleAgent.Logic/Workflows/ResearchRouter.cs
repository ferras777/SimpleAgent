using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Selects a strategy without reading file contents or calling a model.</summary>
internal static class ResearchRouter
{
    internal static (ResearchMode Mode, string Reason) Choose(AgentTask task, ResearchMode requested,
        int turns, bool reviewAvailable)
    {
        if (requested != ResearchMode.Auto)
        {
            return (requested, "Selected mode");
        }
        if (task.OffersBuiltInTool(ToolNames.WRITE_REPORT) || task.ExternalTools.Count != 0)
        {
            return (ResearchMode.Single, "Keep external operations in one run");
        }
        bool document = task.Attachment is not null;
        bool multiple = task.Files.Length > 1 || task.Attachment?.Archive is not null;
        bool review = _review.Any(term => task.Question.Contains(term, StringComparison.OrdinalIgnoreCase));
        if (review && reviewAvailable && turns >= MIN_REVIEW_TURNS && task.PreviousResponse is null)
        {
            return (ResearchMode.Team, "Independent review requested");
        }
        if (turns >= MIN_WORKFLOW_TURNS && (multiple || document && (review ||
            _verification.Any(term => task.Question.Contains(term, StringComparison.OrdinalIgnoreCase)))))
        {
            return (ResearchMode.Workflow, multiple ? "Multiple documents" : "Check document evidence");
        }
        return (ResearchMode.Single, "No additional verification selected");
    }

    private const int MIN_REVIEW_TURNS = 3;
    private const int MIN_WORKFLOW_TURNS = 4;
    private static readonly string[] _review =
        ["independent review", "second opinion", "independently review", "второе мнение", "независимую проверку"];
    private static readonly string[] _verification =
        ["verify", "reconcile", "audit", "cross-check", "conflict", "проверь", "сверь", "сопостав", "противореч"];
}
