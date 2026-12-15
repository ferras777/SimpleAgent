namespace SimpleAgent.Models.Runs;

/// <summary>Specifies the execution strategy requested for one research task.</summary>
public enum ResearchMode
{
    /// <summary>Use the research harness alone.</summary>
    Single,
    /// <summary>Choose a strategy from task signals and available capacity.</summary>
    Auto,
    /// <summary>Verify evidence after research.</summary>
    Workflow,
    /// <summary>Reserve one request for a separate reviewer.</summary>
    Team
}
