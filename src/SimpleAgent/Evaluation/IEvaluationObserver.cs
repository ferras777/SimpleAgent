using SimpleAgent.Abstractions;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Evaluation;

/// <summary>Tracks calls and usage for a single evaluation row.</summary>
internal interface IEvaluationObserver : IRunObserver
{
    /// <summary>Resets counters before a new evaluation task.</summary>
    void BeginTask();
    int StartedTurns { get; }
    int CompletedTurns { get; }
    long? Tokens { get; }
    IReadOnlyList<ToolAttempt> Calls { get; }
}
