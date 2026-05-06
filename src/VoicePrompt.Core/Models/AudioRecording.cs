namespace VoicePrompt.Core.Models;

public class AudioRecording
{
    public string FilePath { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public long FileSizeBytes { get; set; }
    public double AverageVolume { get; set; }
    public bool IsSilence => AverageVolume < 0.01;
}
