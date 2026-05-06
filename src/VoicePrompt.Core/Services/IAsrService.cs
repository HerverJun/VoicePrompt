using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Services;

public interface IAsrService
{
    Task<TranscriptResult> TranscribeAsync(AudioRecording recording, CancellationToken ct = default);
}
