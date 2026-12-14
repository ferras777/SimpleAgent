using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Abstractions;

/// <summary>Transcribes a validated voice note using the session's provider.</summary>
public interface ITranscriptionClient
{
    /// <summary>Returns the transcript or a recoverable failure.</summary>
    /// <param name="call">The transcription request.</param>
    /// <param name="audio">The selected audio.</param>
    /// <param name="token">Cancels transcription.</param>
    Task<ToolExecution> TranscribeAsync(FunctionCall call, VoiceNote audio, CancellationToken token);
}
