namespace VoicePrompt.Core.Services;

public interface IOutputService
{
    Task<bool> PasteAsync(string text, CancellationToken ct = default);
    Task CopyOnlyAsync(string text, CancellationToken ct = default);
}
