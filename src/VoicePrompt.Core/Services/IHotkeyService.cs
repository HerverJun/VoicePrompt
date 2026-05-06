namespace VoicePrompt.Core.Services;

public interface IHotkeyService
{
    event EventHandler? RecordKeyPressed;
    event EventHandler? RecordKeyReleased;
    event EventHandler? SwitchModePressed;
    event EventHandler? CancelPressed;
    bool Initialize();
    void Shutdown();
}
