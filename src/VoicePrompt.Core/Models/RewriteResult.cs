namespace VoicePrompt.Core.Models;

public class RewriteResult
{
    public string Text { get; set; } = string.Empty;
    public long DurationMs { get; set; }
    public RewriteMode Mode { get; set; }
    public bool IsEmpty => string.IsNullOrWhiteSpace(Text);
}
