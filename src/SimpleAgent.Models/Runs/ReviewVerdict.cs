namespace SimpleAgent.Models.Runs;

/// <summary>Outcome of a specialist check, including a locally rejected response.</summary>
public enum ReviewVerdict
{
    /// <summary>The response failed contract or evidence checks.</summary>
    Invalid,
    /// <summary>The draft was accepted unchanged.</summary>
    Approve,
    /// <summary>The reviewer supplied an evidence-backed replacement.</summary>
    Correct,
    /// <summary>More information is needed to verify the draft.</summary>
    Uncertain
}
