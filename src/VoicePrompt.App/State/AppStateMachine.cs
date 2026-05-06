using System.IO;
using Microsoft.Extensions.Logging;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Prompting;
using VoicePrompt.Core.Services;

namespace VoicePrompt.App.State;

public class AppStateMachine
{
    private readonly IAudioRecorder _audioRecorder;
    private readonly IAsrService _asrService;
    private readonly IRewriteService _rewriteService;
    private readonly IOutputService _outputService;
    private readonly IHistoryService _historyService;
    private readonly IConfigService _configService;
    private readonly ModePromptProvider _promptProvider;
    private readonly ILogger<AppStateMachine> _logger;

    private AppState _state = AppState.Idle;
    private readonly SemaphoreSlim _stateLock = new(1, 1);
    private RewriteMode _currentMode;
    private string? _lastRecordingPath;

    public AppState CurrentState => _state;
    public RewriteMode CurrentMode => _currentMode;

    public event EventHandler<AppState>? StateChanged;
    public event EventHandler<RewriteMode>? ModeChanged;
    public event EventHandler<string>? StatusMessage;

    public AppStateMachine(
        IAudioRecorder audioRecorder,
        IAsrService asrService,
        IRewriteService rewriteService,
        IOutputService outputService,
        IHistoryService historyService,
        IConfigService configService,
        ModePromptProvider promptProvider,
        ILogger<AppStateMachine> logger)
    {
        _audioRecorder = audioRecorder;
        _asrService = asrService;
        _rewriteService = rewriteService;
        _outputService = outputService;
        _historyService = historyService;
        _configService = configService;
        _promptProvider = promptProvider;
        _logger = logger;

        _currentMode = RewriteModeExtensions.FromConfigString(configService.Config.Mode.Default);
    }

    public async Task StartRecordingAsync()
    {
        await _stateLock.WaitAsync();
        try
        {
            if (_state != AppState.Idle)
            {
                _logger.LogWarning("状态不为 Idle，忽略录音请求: {State}", _state);
                return;
            }

            SetState(AppState.Recording);
            ShowStatus("录音中...");
            await _audioRecorder.StartAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "开始录音失败");
            SetState(AppState.Idle);
            ShowStatus("录音失败");
        }
        finally
        {
            _stateLock.Release();
        }
    }

    public async Task StopRecordingAsync()
    {
        await _stateLock.WaitAsync();
        try
        {
            if (_state != AppState.Recording)
            {
                return;
            }

            ShowStatus("处理中...");
            var recording = await _audioRecorder.StopAsync();

            if (recording.Duration.TotalSeconds < _configService.Config.Audio.MinRecordSeconds)
            {
                _logger.LogInformation("录音过短 ({Seconds}s)，已忽略", recording.Duration.TotalSeconds);
                CleanupRecording(recording.FilePath);
                SetState(AppState.Idle);
                ShowStatus("录音过短");
                return;
            }

            if (_configService.Config.Audio.SilenceCancelEnabled && recording.IsSilence)
            {
                _logger.LogInformation("录音为静音，已取消");
                CleanupRecording(recording.FilePath);
                SetState(AppState.Idle);
                ShowStatus("静音已取消");
                return;
            }

            _lastRecordingPath = recording.FilePath;
            _ = Task.Run(() => ProcessAsync(recording));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "停止录音失败");
            SetState(AppState.Idle);
            ShowStatus("处理失败");
        }
        finally
        {
            _stateLock.Release();
        }
    }

    public async Task CancelRecordingAsync()
    {
        await _stateLock.WaitAsync();
        try
        {
            if (_state == AppState.Recording)
            {
                await _audioRecorder.CancelAsync();
                SetState(AppState.Idle);
                ShowStatus("已取消");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "取消录音失败");
        }
        finally
        {
            _stateLock.Release();
        }
    }

    public void SwitchMode()
    {
        var modes = Enum.GetValues<RewriteMode>();
        var currentIndex = Array.IndexOf(modes, _currentMode);
        _currentMode = modes[(currentIndex + 1) % modes.Length];
        ModeChanged?.Invoke(this, _currentMode);
        ShowStatus($"模式: {_currentMode.GetDisplayName()}");
    }

    private async Task ProcessAsync(AudioRecording recording)
    {
        try
        {
            SetState(AppState.Transcribing);
            ShowStatus("正在转写...");

            using var asrCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var transcript = await _asrService.TranscribeAsync(recording, asrCts.Token);

            if (transcript.IsEmpty)
            {
                _logger.LogInformation("ASR 结果为空");
                CleanupRecording(recording.FilePath);
                SetState(AppState.Idle);
                ShowStatus("未识别到语音");
                return;
            }

            SetState(AppState.Rewriting);
            ShowStatus("正在整理...");

            using var rewriteCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var rewrite = await _rewriteService.RewriteAsync(transcript.Text, _currentMode, rewriteCts.Token);

            if (rewrite.IsEmpty)
            {
                _logger.LogWarning("LLM 输出为空，使用原始转写");
                rewrite.Text = transcript.Text;
            }

            SetState(AppState.Pasting);
            ShowStatus("正在粘贴...");

            var pasted = await _outputService.PasteAsync(rewrite.Text);

            if (pasted)
            {
                ShowStatus("已粘贴");
            }
            else
            {
                ShowStatus("已复制到剪贴板");
            }

            await SaveHistoryAsync(transcript, rewrite);
            CleanupRecording(recording.FilePath);
            SetState(AppState.Idle);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("处理超时");
            CleanupRecording(recording.FilePath);
            SetState(AppState.Idle);
            ShowStatus("处理超时");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理流程失败");
            CleanupRecording(recording.FilePath);
            SetState(AppState.Idle);
            ShowStatus("处理失败");
        }
    }

    private async Task SaveHistoryAsync(TranscriptResult transcript, RewriteResult rewrite)
    {
        try
        {
            if (!_configService.Config.Privacy.SaveHistory)
                return;

            var item = new HistoryItem
            {
                Mode = _currentMode,
                Raw = transcript.Text,
                Output = rewrite.Text,
                AsrModel = _configService.Config.Asr.Model,
                RewriteModel = _configService.Config.Rewrite.Model,
                AsrMs = transcript.DurationMs,
                RewriteMs = rewrite.DurationMs
            };

            await _historyService.AddAsync(item);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存历史记录失败");
        }
    }

    private void CleanupRecording(string? filePath)
    {
        if (filePath == null) return;
        if (!_configService.Config.Privacy.SaveAudio)
        {
            try { File.Delete(filePath); } catch { }
        }
    }

    private void SetState(AppState state)
    {
        _state = state;
        StateChanged?.Invoke(this, state);
    }

    private void ShowStatus(string message)
    {
        StatusMessage?.Invoke(this, message);
    }
}

public enum AppState
{
    Idle,
    Recording,
    Transcribing,
    Rewriting,
    Pasting,
    Error
}
