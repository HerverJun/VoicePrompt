using System.Diagnostics;
using NAudio.Wave;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Services;

namespace VoicePrompt.Infrastructure.Audio;

public class NAudioRecorder : IAudioRecorder
{
    private WaveInEvent? _waveIn;
    private WaveFileWriter? _writer;
    private string? _tempFilePath;
    private readonly Stopwatch _stopwatch = new();
    private readonly List<float> _samples = new();
    private readonly int _sampleRate;
    private readonly int _channels;
    private readonly int _maxRecordSeconds;
    private readonly object _lock = new();
    private bool _isRecording;

    public NAudioRecorder(int sampleRate = 16000, int channels = 1, int maxRecordSeconds = 90)
    {
        _sampleRate = sampleRate;
        _channels = channels;
        _maxRecordSeconds = maxRecordSeconds;
    }

    public Task StartAsync(CancellationToken ct = default)
    {
        lock (_lock)
        {
            if (_isRecording)
                throw new InvalidOperationException("录音已在进行中");

            _samples.Clear();
            _stopwatch.Restart();
            _isRecording = true;

            _tempFilePath = Path.Combine(Path.GetTempPath(), $"voiceprompt_{Guid.NewGuid():N}.wav");

            _waveIn = new WaveInEvent
            {
                WaveFormat = new WaveFormat(_sampleRate, 16, _channels),
                BufferMilliseconds = 100
            };

            _writer = new WaveFileWriter(_tempFilePath, _waveIn.WaveFormat);

            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.RecordingStopped += OnRecordingStopped;

            _waveIn.StartRecording();
        }

        return Task.CompletedTask;
    }

    public async Task<AudioRecording> StopAsync(CancellationToken ct = default)
    {
        lock (_lock)
        {
            if (!_isRecording)
                throw new InvalidOperationException("录音未开始");

            _waveIn?.StopRecording();
            _stopwatch.Stop();
            _isRecording = false;
        }

        await Task.Delay(200, ct);

        lock (_lock)
        {
            _writer?.Dispose();
            _writer = null;
            _waveIn?.Dispose();
            _waveIn = null;

            var fileInfo = new FileInfo(_tempFilePath!);
            var avgVolume = _samples.Count > 0 ? _samples.Average(x => Math.Abs(x)) : 0;

            return new AudioRecording
            {
                FilePath = _tempFilePath!,
                Duration = _stopwatch.Elapsed,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                AverageVolume = avgVolume
            };
        }
    }

    public Task CancelAsync()
    {
        lock (_lock)
        {
            if (!_isRecording)
                return Task.CompletedTask;

            _waveIn?.StopRecording();
            _stopwatch.Stop();
            _isRecording = false;
        }

        Task.Delay(100).Wait();

        lock (_lock)
        {
            _writer?.Dispose();
            _writer = null;
            _waveIn?.Dispose();
            _waveIn = null;

            if (_tempFilePath != null && File.Exists(_tempFilePath))
            {
                try { File.Delete(_tempFilePath); } catch { /* ignore */ }
            }
        }

        return Task.CompletedTask;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        lock (_lock)
        {
            if (!_isRecording || _writer == null) return;

            _writer.Write(e.Buffer, 0, e.BytesRecorded);

            for (int i = 0; i < e.BytesRecorded; i += 2)
            {
                short sample = (short)(e.Buffer[i] | (e.Buffer[i + 1] << 8));
                _samples.Add(sample / 32768f);
            }

            if (_stopwatch.Elapsed.TotalSeconds >= _maxRecordSeconds)
            {
                _waveIn?.StopRecording();
            }
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            System.Diagnostics.Debug.WriteLine($"录音异常: {e.Exception.Message}");
        }
    }
}
