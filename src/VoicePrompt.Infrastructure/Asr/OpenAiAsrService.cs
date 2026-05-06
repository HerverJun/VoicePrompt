using System.Diagnostics;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Services;

namespace VoicePrompt.Infrastructure.Asr;

public class OpenAiAsrService : IAsrService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly ILogger<OpenAiAsrService> _logger;

    public OpenAiAsrService(HttpClient httpClient, string apiKey, string model, ILogger<OpenAiAsrService> logger)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _apiKey = apiKey;
        _model = model;
        _logger = logger;
    }

    public async Task<TranscriptResult> TranscribeAsync(AudioRecording recording, CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("API Key 未配置。请设置 OPENAI_API_KEY 环境变量。");
            }

            if (!File.Exists(recording.FilePath))
            {
                throw new FileNotFoundException("音频文件不存在", recording.FilePath);
            }

            using var content = new MultipartFormDataContent();
            await using var fileStream = File.OpenRead(recording.FilePath);
            var fileContent = new StreamContent(fileStream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
            content.Add(fileContent, "file", "audio.wav");
            content.Add(new StringContent(_model), "model");
            content.Add(new StringContent("text"), "response_format");

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = content;

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("ASR API 错误: {StatusCode} - {Error}", response.StatusCode, errorBody);
                throw new HttpRequestException($"ASR 请求失败: {response.StatusCode}");
            }

            var text = await response.Content.ReadAsStringAsync(ct);

            return new TranscriptResult
            {
                Text = text.Trim(),
                DurationMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "ASR 转写失败");
            throw;
        }
    }
}
