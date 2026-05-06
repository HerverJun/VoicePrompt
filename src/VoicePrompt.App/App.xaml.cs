using System.IO;
using System.Net.Http;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VoicePrompt.App.State;
using VoicePrompt.Core.Prompting;
using VoicePrompt.Core.Services;
using VoicePrompt.Infrastructure.Asr;
using VoicePrompt.Infrastructure.Audio;
using VoicePrompt.Infrastructure.Config;
using VoicePrompt.Infrastructure.History;
using VoicePrompt.Infrastructure.Rewrite;

namespace VoicePrompt.App;

public partial class App : Application
{
    private IHost? _host;
    private TrayIconService? _trayIcon;
    private ToastService? _toast;

    public IHistoryService HistoryService => _host!.Services.GetRequiredService<IHistoryService>();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Information);
                logging.AddConsole();
                logging.AddDebug();
            })
            .ConfigureServices((context, services) =>
            {
                // Config
                services.AddSingleton<IConfigService>(_ =>
                {
                    var configService = new TomlConfigService();
                    configService.Load();
                    return configService;
                });

                // HttpClient
                services.AddHttpClient();

                // Prompt Provider
                services.AddSingleton(_ =>
                {
                    var provider = new ModePromptProvider();
                    var promptsDir = Path.Combine(AppContext.BaseDirectory, "Prompting", "Prompts");
                    if (!Directory.Exists(promptsDir))
                    {
                        // Fallback to project directory during development
                        var devDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "VoicePrompt.Core", "Prompting", "Prompts"));
                        if (Directory.Exists(devDir))
                            promptsDir = devDir;
                    }
                    provider.LoadPrompts(promptsDir);
                    return provider;
                });

                // Audio
                services.AddSingleton<IAudioRecorder>(sp =>
                {
                    var config = sp.GetRequiredService<IConfigService>().Config;
                    return new NAudioRecorder(config.Audio.SampleRate, config.Audio.Channels, config.Audio.MaxRecordSeconds);
                });

                // ASR
                services.AddSingleton<IAsrService>(sp =>
                {
                    var config = sp.GetRequiredService<IConfigService>();
                    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
                    var logger = sp.GetRequiredService<ILogger<OpenAiAsrService>>();
                    return new OpenAiAsrService(httpClient, config.GetApiKey(), config.Config.Asr.Model, logger);
                });

                // Rewrite
                services.AddSingleton<IRewriteService>(sp =>
                {
                    var config = sp.GetRequiredService<IConfigService>();
                    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
                    var promptProvider = sp.GetRequiredService<ModePromptProvider>();
                    var logger = sp.GetRequiredService<ILogger<OpenAiRewriteService>>();
                    return new OpenAiRewriteService(
                        httpClient,
                        config.GetApiKey(),
                        config.Config.Rewrite.Model,
                        config.Config.Rewrite.Temperature,
                        config.Config.Rewrite.MaxOutputTokens,
                        promptProvider,
                        logger);
                });

                // Output
                services.AddSingleton<IOutputService, ClipboardOutputService>();

                // History
                services.AddSingleton<IHistoryService>(sp =>
                {
                    var config = sp.GetRequiredService<IConfigService>().Config;
                    var logger = sp.GetRequiredService<ILogger<JsonlHistoryService>>();
                    return new JsonlHistoryService(maxItems: config.App.HistoryLimit, logger: logger);
                });

                // State Machine
                services.AddSingleton<AppStateMachine>();

                // UI Services
                services.AddSingleton<ToastService>();
            })
            .Build();

        var stateMachine = _host.Services.GetRequiredService<AppStateMachine>();
        _toast = _host.Services.GetRequiredService<ToastService>();

        stateMachine.StatusMessage += (s, msg) => _toast?.Show(msg);

        var mainWindow = new MainWindow();
        mainWindow.Show();
        mainWindow.Hide();

        _trayIcon = new TrayIconService(stateMachine, _host.Services.GetRequiredService<ILogger<TrayIconService>>());
        _trayIcon.Initialize(mainWindow);

        _toast.Show("VoicePrompt 已启动");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _toast?.Dispose();
        _host?.Dispose();
        base.OnExit(e);
    }
}
