namespace SealBot;

/// <summary>A short entry in the activity view of a run.</summary>
/// <param name="Label">The step name.</param>
/// <param name="Summary">The visible result of this step.</param>
internal sealed record ActivityLine(string Label, string Summary);
