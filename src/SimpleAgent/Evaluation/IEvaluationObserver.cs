using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Evaluation;

/// <summary>Tracks calls and usage for a single evaluation row.</summary>
internal interface IEvaluationObserver : IRunObserver
{
    /// <summary>Resets counters before a new evaluation task.</summary>
    /// <param name="row">Reference values for this task, kept separate from the model input.</param>
    void BeginTask(DatasetRow row);
    bool? ArgumentsMatch { get; }
    bool? SourcesMatch { get; }
    double? EvidenceCoverage { get; }
    int RepeatedCalls { get; }
    ResearchMode? SelectedMode { get; }
    int StartedTurns { get; }
    int CompletedTurns { get; }
    long? Tokens { get; }
    IReadOnlyList<ToolAttempt> Calls { get; }
}
