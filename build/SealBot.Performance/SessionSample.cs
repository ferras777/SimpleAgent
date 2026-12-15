namespace SealBot.Performance;

/// <summary>Live objects and memory after the reset command, an idle pause and forced collection.</summary>
/// <param name="Cycles">Number of completed chats.</param>
/// <param name="ManagedMiB">Live managed memory in MiB.</param>
/// <param name="PrivateMiB">Private committed process memory in MiB.</param>
/// <param name="Entries">Reachable messages and log groups from prior chats.</param>
/// <param name="Documents">Loaded documents still reachable.</param>
/// <param name="Cards">Loaded checklists still reachable.</param>
/// <param name="PriorDocuments">Reachable documents excluding the most recently reset chat.</param>
/// <param name="PriorCards">Reachable checklists excluding the most recently reset chat.</param>
internal sealed record SessionSample(int Cycles, double ManagedMiB, double PrivateMiB,
    int Entries, int Documents, int Cards, int PriorDocuments, int PriorCards);
