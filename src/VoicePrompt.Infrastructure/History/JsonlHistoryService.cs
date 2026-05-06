using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Services;

namespace VoicePrompt.Infrastructure.History;

public class JsonlHistoryService : IHistoryService
{
    private readonly string _historyPath;
    private readonly int _maxItems;
    private readonly ILogger<JsonlHistoryService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JsonlHistoryService(string? basePath = null, int maxItems = 100, ILogger<JsonlHistoryService>? logger = null)
    {
        var dir = basePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VoicePrompt");
        Directory.CreateDirectory(dir);
        _historyPath = Path.Combine(dir, "history.jsonl");
        _maxItems = maxItems;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<JsonlHistoryService>.Instance;
    }

    public async Task AddAsync(HistoryItem item, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var line = JsonSerializer.Serialize(item);
            await File.AppendAllTextAsync(_historyPath, line + Environment.NewLine, Encoding.UTF8, ct);
        }
        finally
        {
            _lock.Release();
        }

        // Trim outside the lock to avoid blocking readers
        _ = TrimAsync(ct);
    }

    public async Task<IReadOnlyList<HistoryItem>> GetRecentAsync(int count = 100, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (!File.Exists(_historyPath))
                return Array.Empty<HistoryItem>();

            var lines = await File.ReadAllLinesAsync(_historyPath, Encoding.UTF8, ct);
            var items = new List<HistoryItem>();

            foreach (var line in lines.Reverse().Take(count))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var item = JsonSerializer.Deserialize<HistoryItem>(line);
                    if (item != null) items.Add(item);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "解析历史记录行失败");
                }
            }

            items.Reverse();
            return items;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (!File.Exists(_historyPath)) return;

            var lines = await File.ReadAllLinesAsync(_historyPath, Encoding.UTF8, ct);
            var filtered = lines.Where(line =>
            {
                try
                {
                    var item = JsonSerializer.Deserialize<HistoryItem>(line);
                    return item?.Id != id;
                }
                catch
                {
                    return true;
                }
            });

            await File.WriteAllLinesAsync(_historyPath, filtered, Encoding.UTF8, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (File.Exists(_historyPath))
            {
                File.Delete(_historyPath);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task TrimAsync(CancellationToken ct)
    {
        var acquired = await _lock.WaitAsync(0, ct);
        if (!acquired) return; // Another operation is in progress, skip trim

        try
        {
            if (!File.Exists(_historyPath)) return;

            var lines = (await File.ReadAllLinesAsync(_historyPath, Encoding.UTF8, ct))
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            if (lines.Count > _maxItems)
            {
                lines = lines.Skip(lines.Count - _maxItems).ToList();
                await File.WriteAllLinesAsync(_historyPath, lines, Encoding.UTF8, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "修剪历史记录文件失败");
        }
        finally
        {
            _lock.Release();
        }
    }
}
