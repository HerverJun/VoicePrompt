using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Extensions.Logging;
using VoicePrompt.Core.Services;

namespace VoicePrompt.App;

public class ClipboardOutputService : IOutputService
{
    private readonly ILogger<ClipboardOutputService> _logger;
    private string? _originalClipboardText;

    public ClipboardOutputService(ILogger<ClipboardOutputService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> PasteAsync(string text, CancellationToken ct = default)
    {
        try
        {
            SaveClipboard();
            SetClipboardText(text);
            await Task.Delay(80, ct);

            var targetWindow = GetForegroundWindow();
            SimulateCtrlV();
            await Task.Delay(50, ct);

            var currentWindow = GetForegroundWindow();
            if (currentWindow != targetWindow)
            {
                _logger.LogWarning("粘贴期间焦点窗口发生变化，可能粘贴到错误位置");
            }

            await Task.Delay(650, ct);
            RestoreClipboard();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "粘贴失败");
            try { SetClipboardText(text); } catch { }
            return false;
        }
    }

    public async Task CopyOnlyAsync(string text, CancellationToken ct = default)
    {
        try
        {
            SetClipboardText(text);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "复制到剪贴板失败");
        }
    }

    private void SaveClipboard()
    {
        _originalClipboardText = null;
        try
        {
            if (Clipboard.ContainsText())
            {
                _originalClipboardText = Clipboard.GetText();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "保存剪贴板内容失败");
        }
    }

    private void RestoreClipboard()
    {
        try
        {
            if (_originalClipboardText != null)
            {
                Clipboard.SetText(_originalClipboardText);
            }
            else
            {
                Clipboard.Clear();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "恢复剪贴板内容失败");
        }
    }

    private static void SetClipboardText(string text)
    {
        var retry = 0;
        while (retry < 5)
        {
            try
            {
                Clipboard.SetText(text);
                return;
            }
            catch (COMException)
            {
                retry++;
                Thread.Sleep(50);
            }
        }
    }

    private static void SimulateCtrlV()
    {
        var inputs = new INPUT[4];

        inputs[0] = CreateKeyInput(VK_CONTROL, true);
        inputs[1] = CreateKeyInput(0x56, true);
        inputs[2] = CreateKeyInput(0x56, false);
        inputs[3] = CreateKeyInput(VK_CONTROL, false);

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private static INPUT CreateKeyInput(ushort vk, bool down)
    {
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    dwFlags = down ? 0 : KEYEVENTF_KEYUP,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_CONTROL = 0x11;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public INPUTUNION U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }
}
