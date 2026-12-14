using Spectre.Console;

namespace SimpleAgent.Terminal;

/// <summary>Replays a validated recording without starting model services.</summary>
internal interface ITracePlayback
{
    /// <summary>Plays recorded events in their original order.</summary>
    /// <param name="path">The recording path.</param>
    /// <param name="token">Cancels playback.</param>
    Task ReplayAsync(string path, CancellationToken token);
}
