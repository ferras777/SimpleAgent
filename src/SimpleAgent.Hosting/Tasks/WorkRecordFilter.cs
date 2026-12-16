namespace SimpleAgent.Hosting;

/// <summary>Local field hints that exclude result values and information from sibling branches.</summary>
/// <param name="Category">Observed subject matching the question.</param>
/// <param name="Condition">Requested status or measure.</param>
internal sealed record WorkRecordFilter(string Category, string Condition);
