using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Services;

public interface IConfigService
{
    AppConfig Config { get; }
    event EventHandler? ConfigReloaded;
    void Load();
    void Reload();
    string GetApiKey();
}
