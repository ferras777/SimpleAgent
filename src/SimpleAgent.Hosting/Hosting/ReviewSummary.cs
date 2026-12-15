using SimpleAgent.Models.Runs;

namespace SimpleAgent.Hosting;

/// <summary>Describes a review decision consistently in CLI and desktop timelines.</summary>
public static class ReviewSummary
{
    /// <summary>Formats the action and number of quoted passages without exposing their content.</summary>
    /// <param name="review">The validated decision for this turn.</param>
    public static string Describe(ReviewDecision review)
    {
        ArgumentNullException.ThrowIfNull(review);
        string action = review.Verdict switch
        {
            ReviewVerdict.Approve => "Draft approved",
            ReviewVerdict.Correct => "Answer corrected",
            ReviewVerdict.Uncertain => "More evidence needed",
            _ => "Invalid review ignored"
        };
        return review.Evidence.Length switch
        {
            0 => action,
            1 => $"{action} · 1 quoted passage",
            var count => $"{action} · {count} quoted passages"
        };
    }
}
