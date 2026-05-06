using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Services;

public interface IAudioRecorder
{
    Task StartAsync(CancellationToken ct = default);
    Task<AudioRecording> StopAsync(CancellationToken ct = default);
    Task CancelAsync();
}
