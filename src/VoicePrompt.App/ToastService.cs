using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace VoicePrompt.App;

public class ToastService
{
    private Window? _toastWindow;
    private Label? _label;
    private readonly object _lock = new();

    public void Show(string message, int durationMs = 2000)
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            lock (_lock)
            {
                EnsureWindow();
                if (_label == null || _toastWindow == null) return;

                _label.Content = message;
                _toastWindow.Opacity = 1;
                _toastWindow.Show();
                _toastWindow.Activate();

                // Auto-hide after duration
                var timer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(durationMs)
                };
                timer.Tick += (s, e) =>
                {
                    timer.Stop();
                    Hide();
                };
                timer.Start();
            }
        });
    }

    public void Hide()
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            lock (_lock)
            {
                if (_toastWindow != null)
                {
                    var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(300));
                    fade.Completed += (s, e) => _toastWindow.Hide();
                    _toastWindow.BeginAnimation(UIElement.OpacityProperty, fade);
                }
            }
        });
    }

    private void EnsureWindow()
    {
        if (_toastWindow != null) return;

        _toastWindow = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = new SolidColorBrush(Color.FromArgb(230, 40, 40, 40)),
            Foreground = Brushes.White,
            Width = 300,
            Height = 60,
            Topmost = true,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = (SystemParameters.PrimaryScreenWidth - 300) / 2,
            Top = SystemParameters.PrimaryScreenHeight - 120
        };

        _label = new Label
        {
            Content = "",
            FontSize = 16,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Foreground = Brushes.White
        };

        _toastWindow.Content = _label;
    }
}
