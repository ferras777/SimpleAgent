using System.Text.Json.Serialization;

namespace SimpleAgent.Hosting;

/// <summary>Execution strategies available to an adaptive saved task.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WorkStrategy>))]
public enum WorkStrategy
{
    /// <summary>Answer directly with one research session.</summary>
    Single,
    /// <summary>Plan and validate ordered steps.</summary>
    CheckedSequential,
    /// <summary>Permit independent reads to run together in a checked plan.</summary>
    CheckedParallel
}
