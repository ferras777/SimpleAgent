namespace SimpleAgent.Durability;

/// <summary>Signals an intentional stop before a new request or a user's approval decision.</summary>
internal sealed class ResearchPausedException : OperationCanceledException;
