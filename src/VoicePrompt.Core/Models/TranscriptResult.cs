namespace VoicePrompt.Core.Models;

public class TranscriptResult
{
    public string Text { get; set; } = string.Empty;
    public long DurationMs { get; set; }
    public bool IsEmpty => string.IsNullOrWhiteSpace(Text);
}
