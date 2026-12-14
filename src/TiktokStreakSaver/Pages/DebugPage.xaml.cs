using TiktokStreakSaver.Platforms.Android.Services;

namespace TiktokStreakSaver.Pages;

public partial class DebugPage : ContentPage
{
    private IDispatcherTimer? _refreshTimer;

    public DebugPage()
    {
        InitializeComponent();
        RefreshLogs();

        _refreshTimer = Dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(2);
        _refreshTimer.Tick += (s, e) => RefreshLogs();
        _refreshTimer.Start();
    }

    private void RefreshLogs()
    {
#if ANDROID
        var logs = StreakService.GetLogs();
        LogLabel.Text = string.Join("\n", logs.AsEnumerable().Reverse().Take(500));
#else
        LogLabel.Text = "Bu özellik yalnızca Android'de kullanılabilir.";
#endif
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        _refreshTimer?.Stop();
        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object sender, EventArgs e)
    {
#if ANDROID
        StreakService.ClearLogs();
        RefreshLogs();
#endif
    }
}
