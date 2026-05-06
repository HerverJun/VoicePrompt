using System.Text;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Services;

namespace VoicePrompt.Infrastructure.Config;

public class TomlConfigService : IConfigService
{
    private readonly string _configPath;
    private readonly string _configDir;
    private AppConfig _config = new();

    public AppConfig Config => _config;
    public event EventHandler? ConfigReloaded;

    public TomlConfigService(string? basePath = null)
    {
        _configDir = basePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VoicePrompt");
        _configPath = Path.Combine(_configDir, "config.toml");
    }

    public void Load()
    {
        Directory.CreateDirectory(_configDir);

        if (!File.Exists(_configPath))
        {
            CreateDefaultConfig();
        }

        var toml = File.ReadAllText(_configPath, Encoding.UTF8);
        var table = SimpleTomlParser.Parse(toml);

        _config = ParseConfig(table);
    }

    public void Reload()
    {
        Load();
        ConfigReloaded?.Invoke(this, EventArgs.Empty);
    }

    public string GetApiKey()
    {
        var envKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
            return envKey;

        return string.Empty;
    }

    private void CreateDefaultConfig()
    {
        var defaultConfig = @"[app]
language = ""zh-CN""
start_with_windows = false
show_toast = true
save_history = true
history_limit = 100

[hotkey]
record = ""CapsLock""
switch_mode = ""F8""
cancel = ""Esc""

[audio]
device = ""default""
sample_rate = 16000
channels = 1
max_record_seconds = 90
min_record_seconds = 0.5
silence_cancel_enabled = true

[asr]
provider = ""openai""
model = ""gpt-4o-mini-transcribe""
high_quality_model = ""gpt-4o-transcribe""
response_format = ""text""

[rewrite]
provider = ""openai""
model = ""gpt-4.1-mini""
temperature = 0.2
max_output_tokens = 1800

[output]
auto_paste = true
restore_clipboard = true
paste_delay_ms = 80
restore_clipboard_delay_ms = 700
fallback_copy_only = true

[mode]
default = ""prompt_builder""

[privacy]
save_audio = false
save_history = true
log_raw_transcript = false
log_rewritten_text = false
";

        File.WriteAllText(_configPath, defaultConfig, Encoding.UTF8);
    }

    private static AppConfig ParseConfig(Dictionary<string, Dictionary<string, string>> table)
    {
        var config = new AppConfig();

        config.App.Language = table.GetString("app", "language", "zh-CN")!;
        config.App.StartWithWindows = table.GetBool("app", "start_with_windows", false);
        config.App.ShowToast = table.GetBool("app", "show_toast", true);
        config.App.SaveHistory = table.GetBool("app", "save_history", true);
        config.App.HistoryLimit = table.GetInt("app", "history_limit", 100);

        config.Hotkey.Record = table.GetString("hotkey", "record", "CapsLock")!;
        config.Hotkey.SwitchMode = table.GetString("hotkey", "switch_mode", "F8")!;
        config.Hotkey.Cancel = table.GetString("hotkey", "cancel", "Esc")!;

        config.Audio.Device = table.GetString("audio", "device", "default")!;
        config.Audio.SampleRate = table.GetInt("audio", "sample_rate", 16000);
        config.Audio.Channels = table.GetInt("audio", "channels", 1);
        config.Audio.MaxRecordSeconds = table.GetInt("audio", "max_record_seconds", 90);
        config.Audio.MinRecordSeconds = table.GetDouble("audio", "min_record_seconds", 0.5);
        config.Audio.SilenceCancelEnabled = table.GetBool("audio", "silence_cancel_enabled", true);

        config.Asr.Provider = table.GetString("asr", "provider", "openai")!;
        config.Asr.Model = table.GetString("asr", "model", "gpt-4o-mini-transcribe")!;
        config.Asr.HighQualityModel = table.GetString("asr", "high_quality_model", "gpt-4o-transcribe")!;
        config.Asr.ResponseFormat = table.GetString("asr", "response_format", "text")!;

        config.Rewrite.Provider = table.GetString("rewrite", "provider", "openai")!;
        config.Rewrite.Model = table.GetString("rewrite", "model", "gpt-4.1-mini")!;
        config.Rewrite.Temperature = table.GetDouble("rewrite", "temperature", 0.2);
        config.Rewrite.MaxOutputTokens = table.GetInt("rewrite", "max_output_tokens", 1800);

        config.Output.AutoPaste = table.GetBool("output", "auto_paste", true);
        config.Output.RestoreClipboard = table.GetBool("output", "restore_clipboard", true);
        config.Output.PasteDelayMs = table.GetInt("output", "paste_delay_ms", 80);
        config.Output.RestoreClipboardDelayMs = table.GetInt("output", "restore_clipboard_delay_ms", 700);
        config.Output.FallbackCopyOnly = table.GetBool("output", "fallback_copy_only", true);

        config.Mode.Default = table.GetString("mode", "default", "prompt_builder")!;

        config.Privacy.SaveAudio = table.GetBool("privacy", "save_audio", false);
        config.Privacy.SaveHistory = table.GetBool("privacy", "save_history", true);
        config.Privacy.LogRawTranscript = table.GetBool("privacy", "log_raw_transcript", false);
        config.Privacy.LogRewrittenText = table.GetBool("privacy", "log_rewritten_text", false);

        return config;
    }
}
