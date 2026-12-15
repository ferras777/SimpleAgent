namespace SimpleAgent.Tests;

internal sealed record AutonomousScenario(string Id, string Goal, string? Expected, int Requests, string[] Frames,
        int Repairs = 0, int Replans = 0, string? Reply = null, string? Document = null);
