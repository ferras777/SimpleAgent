namespace SimpleAgent.Models.Runs;

/// <summary>Tracks completed turns without treating a missing provider token count as zero.</summary>
public sealed class RunUsage
{
    /// <summary>Includes one completed response in this run's total.</summary>
    /// <param name="reported">Reported tokens for the response, or null when unavailable.</param>
    public void Include(int? reported)
    {
        if (reported < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reported));
        }

        Tokens += reported;
        Turns++;
    }

    /// <summary>Gets the total when every completed response reported usage.</summary>
    public long? Tokens { get; private set; } = 0;

    /// <summary>Gets the number of completed responses, including recovery attempts.</summary>
    public int Turns { get; private set; }
}
