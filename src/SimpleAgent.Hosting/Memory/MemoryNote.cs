namespace SimpleAgent.Hosting;

/// <summary>A user-maintained note in one local profile.</summary>
/// <param name="Id">Stable database identifier.</param>
/// <param name="Kind">Fact or episode.</param>
/// <param name="Text">The text entered by the user.</param>
public sealed record MemoryNote(long Id, string Kind, string Text);
