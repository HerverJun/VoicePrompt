using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Services;

public interface IHistoryService
{
    Task AddAsync(HistoryItem item, CancellationToken ct = default);
    Task<IReadOnlyList<HistoryItem>> GetRecentAsync(int count = 100, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}
