using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;
using VoicePrompt.App.State;
using VoicePrompt.Core.Models;

namespace VoicePrompt.App;

public class TrayIconService : IDisposable
{
    private readonly AppStateMachine _stateMachine;
    private readonly ILogger<TrayIconService> _logger;
    private HwndSource? _hwndSource;
    private IntPtr _windowHandle;
    private NotifyIconData _notifyData;
    private bool _isDisposed;

    private const int WM_TRAYMESSAGE = 0x800 + 1;
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID_RECORD = 9001;
    private const int HOTKEY_ID_SWITCH_MODE = 9002;
    private const int HOTKEY_ID_CANCEL = 9003;

    private const uint NIM_ADD = 0;
    private const uint NIM_MODIFY = 1;
    private const uint NIM_DELETE = 2;
    private const uint NIF_MESSAGE = 1;
    private const uint NIF_ICON = 2;
    private const uint NIF_TIP = 4;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint WM_RBUTTONUP = 0x0205;

    public TrayIconService(AppStateMachine stateMachine, ILogger<TrayIconService> logger)
    {
        _stateMachine = stateMachine;
        _logger = logger;
        _stateMachine.StateChanged += OnStateChanged;
        _stateMachine.ModeChanged += OnModeChanged;
    }

    public void Initialize(Window window)
    {
        _windowHandle = new WindowInteropHelper(window).Handle;
        _hwndSource = HwndSource.FromHwnd(_windowHandle);
        _hwndSource?.AddHook(WndProc);

        CreateTrayIcon();
        RegisterHotKeys();
    }

    private void CreateTrayIcon()
    {
        var icon = SystemIcons.Application;

        _notifyData = new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _windowHandle,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = WM_TRAYMESSAGE,
            hIcon = icon.Handle,
            szTip = "VoicePrompt - 语音输入助手"
        };

        Shell_NotifyIcon(NIM_ADD, ref _notifyData);
        UpdateTooltip();
    }

    private void RegisterHotKeys()
    {
        RegisterHotKey(_windowHandle, HOTKEY_ID_RECORD, MOD_CONTROL | MOD_WIN, VK_SPACE);
        RegisterHotKey(_windowHandle, HOTKEY_ID_SWITCH_MODE, 0, VK_F8);
        RegisterHotKey(_windowHandle, HOTKEY_ID_CANCEL, 0, VK_ESCAPE);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_TRAYMESSAGE)
        {
            var mouseMsg = (uint)lParam.ToInt32();
            if (mouseMsg == WM_RBUTTONUP)
            {
                ShowContextMenu();
                handled = true;
            }
            else if (mouseMsg == WM_LBUTTONUP)
            {
                ShowHistoryWindow();
                handled = true;
            }
        }
        else if (msg == WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            switch (id)
            {
                case HOTKEY_ID_RECORD:
                    if (_stateMachine.CurrentState == AppState.Idle)
                        _ = _stateMachine.StartRecordingAsync();
                    else if (_stateMachine.CurrentState == AppState.Recording)
                        _ = _stateMachine.StopRecordingAsync();
                    handled = true;
                    break;
                case HOTKEY_ID_SWITCH_MODE:
                    _stateMachine.SwitchMode();
                    handled = true;
                    break;
                case HOTKEY_ID_CANCEL:
                    _ = _stateMachine.CancelRecordingAsync();
                    handled = true;
                    break;
            }
        }
        return IntPtr.Zero;
    }

    private void ShowContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var modeItem = new System.Windows.Controls.MenuItem
        {
            Header = $"当前模式: {_stateMachine.CurrentMode.GetDisplayName()}"
        };
        menu.Items.Add(modeItem);

        var switchItem = new System.Windows.Controls.MenuItem { Header = "切换模式 (F8)" };
        switchItem.Click += (s, e) => _stateMachine.SwitchMode();
        menu.Items.Add(switchItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var historyItem = new System.Windows.Controls.MenuItem { Header = "历史记录" };
        historyItem.Click += (s, e) => ShowHistoryWindow();
        menu.Items.Add(historyItem);

        var configItem = new System.Windows.Controls.MenuItem { Header = "打开配置" };
        configItem.Click += (s, e) => OpenConfig();
        menu.Items.Add(configItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "退出" };
        exitItem.Click += (s, e) => Application.Current.Shutdown();
        menu.Items.Add(exitItem);

        menu.IsOpen = true;
    }

    private void ShowHistoryWindow()
    {
        var historyWindow = new HistoryWindow();
        historyWindow.Show();
    }

    private void OpenConfig()
    {
        var configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VoicePrompt", "config.toml");
        if (File.Exists(configPath))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(configPath)
            {
                UseShellExecute = true
            });
        }
    }

    private void OnStateChanged(object? sender, AppState state)
    {
        UpdateTooltip();
    }

    private void OnModeChanged(object? sender, RewriteMode mode)
    {
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        _notifyData.szTip = $"VoicePrompt [{_stateMachine.CurrentMode.GetDisplayName()}]";
        Shell_NotifyIcon(NIM_MODIFY, ref _notifyData);
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _stateMachine.StateChanged -= OnStateChanged;
        _stateMachine.ModeChanged -= OnModeChanged;

        UnregisterHotKey(_windowHandle, HOTKEY_ID_RECORD);
        UnregisterHotKey(_windowHandle, HOTKEY_ID_SWITCH_MODE);
        UnregisterHotKey(_windowHandle, HOTKEY_ID_CANCEL);

        Shell_NotifyIcon(NIM_DELETE, ref _notifyData);
        _hwndSource?.RemoveHook(WndProc);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint VK_SPACE = 0x20;
    private const uint VK_F8 = 0x77;
    private const uint VK_ESCAPE = 0x1B;
}
