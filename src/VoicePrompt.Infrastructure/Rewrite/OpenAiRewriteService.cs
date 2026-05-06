using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Prompting;
using VoicePrompt.Core.Services;

namespace VoicePrompt.Infrastructure.Rewrite;

public class OpenAiRewriteService : IRewriteService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly double _temperature;
    private readonly int _maxOutputTokens;
    private readonly ModePromptProvider _promptProvider;
    private readonly ILogger<OpenAiRewriteService> _logger;

    public OpenAiRewriteService(
        HttpClient httpClient,
        string apiKey,
        string model,
        double temperature,
        int maxOutputTokens,
        ModePromptProvider promptProvider,
        ILogger<OpenAiRewriteService> logger)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _apiKey = apiKey;
        _model = model;
        _temperature = temperature;
        _maxOutputTokens = maxOutputTokens;
        _promptProvider = promptProvider;
        _logger = logger;
    }

    public async Task<RewriteResult> RewriteAsync(string rawTranscript, RewriteMode mode, CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("API Key 未配置。请设置 OPENAI_API_KEY 环境变量。");
            }

            var systemPrompt = _promptProvider.GetPrompt(mode);
            if (string.IsNullOrWhiteSpace(systemPrompt))
            {
                systemPrompt = _promptProvider.GetPrompt(RewriteMode.Normal);
            }

            var userMessage = $""""
                下面是语音识别得到的原始口述文本，请按当前模式整理：

                <raw_transcript>
                {rawTranscript}
                </raw_transcript>
                """";

            var requestBody = new
            {
                model = _model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userMessage }
                },
                temperature = _temperature,
                max_tokens = GetMaxTokens(mode)
            };

            var json = JsonSerializer.Serialize(requestBody);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = content;

            using var response = await _httpClient.SendAsync(request, ct);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("LLM API 错误: {StatusCode} - {Error}", response.StatusCode, errorBody);
                throw new HttpRequestException($"LLM 请求失败: {response.StatusCode}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(responseJson);
            var text = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? string.Empty;

            return new RewriteResult
            {
                Text = text.Trim(),
                DurationMs = stopwatch.ElapsedMilliseconds,
                Mode = mode
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "LLM 重组失败");
            throw;
        }
    }

    private int GetMaxTokens(RewriteMode mode) => mode switch
    {
        RewriteMode.PromptBuilder => 2000,
        RewriteMode.Todo => 2000,
        RewriteMode.Acceptance => 2000,
        RewriteMode.CodeReview => 2000,
        _ => _maxOutputTokens
    };
}
