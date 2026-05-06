namespace VoicePrompt.Core.Models;

public class AppConfig
{
    public AppSettings App { get; set; } = new();
    public HotkeySettings Hotkey { get; set; } = new();
    public AudioSettings Audio { get; set; } = new();
    public AsrSettings Asr { get; set; } = new();
    public RewriteSettings Rewrite { get; set; } = new();
    public OutputSettings Output { get; set; } = new();
    public ModeSettings Mode { get; set; } = new();
    public PrivacySettings Privacy { get; set; } = new();
}

public class AppSettings
{
    public string Language { get; set; } = "zh-CN";
    public bool StartWithWindows { get; set; } = false;
    public bool ShowToast { get; set; } = true;
    public bool SaveHistory { get; set; } = true;
    public int HistoryLimit { get; set; } = 100;
}

public class HotkeySettings
{
    public string Record { get; set; } = "CapsLock";
    public string SwitchMode { get; set; } = "F8";
    public string Cancel { get; set; } = "Esc";
}

public class AudioSettings
{
    public string Device { get; set; } = "default";
    public int SampleRate { get; set; } = 16000;
    public int Channels { get; set; } = 1;
    public int MaxRecordSeconds { get; set; } = 90;
    public double MinRecordSeconds { get; set; } = 0.5;
    public bool SilenceCancelEnabled { get; set; } = true;
}

public class AsrSettings
{
    public string Provider { get; set; } = "openai";
    public string Model { get; set; } = "gpt-4o-mini-transcribe";
    public string HighQualityModel { get; set; } = "gpt-4o-transcribe";
    public string ResponseFormat { get; set; } = "text";
}

public class RewriteSettings
{
    public string Provider { get; set; } = "openai";
    public string Model { get; set; } = "gpt-4.1-mini";
    public double Temperature { get; set; } = 0.2;
    public int MaxOutputTokens { get; set; } = 1800;
}

public class OutputSettings
{
    public bool AutoPaste { get; set; } = true;
    public bool RestoreClipboard { get; set; } = true;
    public int PasteDelayMs { get; set; } = 80;
    public int RestoreClipboardDelayMs { get; set; } = 700;
    public bool FallbackCopyOnly { get; set; } = true;
}

public class ModeSettings
{
    public string Default { get; set; } = "prompt_builder";
}

public class PrivacySettings
{
    public bool SaveAudio { get; set; } = false;
    public bool SaveHistory { get; set; } = true;
    public bool LogRawTranscript { get; set; } = false;
    public bool LogRewrittenText { get; set; } = false;
}
