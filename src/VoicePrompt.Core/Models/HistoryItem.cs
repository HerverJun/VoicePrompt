namespace VoicePrompt.Core.Models;

public class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public DateTime Time { get; set; } = DateTime.Now;
    public RewriteMode Mode { get; set; }
    public string Raw { get; set; } = string.Empty;
    public string Output { get; set; } = string.Empty;
    public string AsrModel { get; set; } = string.Empty;
    public string RewriteModel { get; set; } = string.Empty;
    public long AsrMs { get; set; }
    public long RewriteMs { get; set; }
}
