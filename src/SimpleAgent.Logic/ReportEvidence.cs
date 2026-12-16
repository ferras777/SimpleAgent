using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Checks ordered source records, the requested decision and any required calculator operations.</summary>
internal static class ReportEvidence
{
    internal static (string Code, string Message)? Issue(AgentTask task, RunResult draft)
    {
        if (task.HostValidatesEvidence || task.ExtractFacts || task.AnswerOnly)
        {
            return null;
        }
        List<string> records = [];
        if (!RequestedLines.Supported(task, draft, records))
        {
            return (EvidenceRejection.SOURCE_LINES, "Requested lines could not be verified against the named files.");
        }
        if (!RequestedResult.Supported(task.Question, draft.Answer, records))
        {
            return (EvidenceRejection.RESULT_FIELD,
                "The result field does not match the requested format or cited records.");
        }
        return RequestedCalculation.Supported(task.Question, draft, records) ? null
            : (EvidenceRejection.CALCULATION,
                "The requested calculator result could not be verified against the answer and cited amounts.");
    }
}
