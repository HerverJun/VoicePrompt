using System.Windows;
using VoicePrompt.Core.Models;
using VoicePrompt.Core.Services;

namespace VoicePrompt.App;

public partial class HistoryWindow : Window
{
    private readonly IHistoryService _historyService;

    public HistoryWindow()
    {
        InitializeComponent();
        _historyService = ((App)Application.Current).HistoryService;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var items = await _historyService.GetRecentAsync(100);
            HistoryGrid.ItemsSource = items;
            StatusText.Text = $"共 {items.Count} 条记录";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"加载失败: {ex.Message}";
        }
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        _ = LoadHistoryAsync();
    }

    private async void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("确定要清空所有历史记录吗？", "确认", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            await _historyService.ClearAsync();
            await LoadHistoryAsync();
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
