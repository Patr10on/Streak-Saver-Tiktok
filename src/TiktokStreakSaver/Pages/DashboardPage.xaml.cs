using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Services.Storage;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class DashboardPage : ContentPage
{
    private readonly SettingsService _settingsService;
    private readonly SessionService _sessionService;
#if ANDROID
    private readonly UpdateService _updateService;
    private bool _isCheckingForUpdates = false;
#endif
    private bool _isAppInForeground = false;
    private bool _suppressMessagePersist;
    private bool _messageSettingsLoaded;
    private string _messageDraft = string.Empty;
    private IDispatcherTimer? _statusTimer;
    private readonly NormalProgressDrawable _normalProgressDrawable;

    public DashboardPage()
    {
        InitializeComponent();
        _settingsService = new SettingsService();
        _sessionService = new SessionService();
#if ANDROID
        _updateService = new UpdateService();
#endif

        _normalProgressDrawable = new NormalProgressDrawable();
        OverviewProgressGraphicsView.Drawable = _normalProgressDrawable;
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await RefreshSessionUiAsync();
            ApplyMessageEditorMode(GetIsRunInProgress());
        });
    }

    private static bool GetIsRunInProgress()
    {
#if ANDROID
        return TiktokStreakSaver.Platforms.Android.Services.StreakService.IsRunning;
#else
        return false;
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isAppInForeground = true;
        SessionState.Changed -= OnSessionStateChanged;
        SessionState.Changed += OnSessionStateChanged;

        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));

        GreetingLabel.Text = "Hoş geldiniz";

        UpdateRunSummary();
        LoadProfilePhoto();
        await RefreshSessionUiAsync();
        LoadSettings();
        UpdateStatus();

        if (_statusTimer == null)
        {
            _statusTimer = Dispatcher.CreateTimer();
            _statusTimer.Interval = TimeSpan.FromSeconds(1);
            _statusTimer.Tick += OnStatusTimerTick;
        }
        _statusTimer.Start();
        OnStatusTimerTick(null, EventArgs.Empty);

        _ = CheckStartupPopupAsync();
    }

    protected override void OnDisappearing()
    {
        if (MessageEditor.IsFocused)
            MessageEditor.Unfocus();

        PersistMessageText();
        base.OnDisappearing();
        _isAppInForeground = false;
        SessionState.Changed -= OnSessionStateChanged;
        if (_statusTimer != null)
        {
            _statusTimer.Stop();
            _statusTimer.Tick -= OnStatusTimerTick;
            _statusTimer = null;
        }
    }

    private void LoadProfilePhoto()
    {
        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfileAvatarImage.Source = ImageSource.FromFile(photoPath);
            ProfileAvatarImage.IsVisible = true;
            ProfileAvatarPlaceholder.IsVisible = false;
            ProfileAvatarImage.Clip = new EllipseGeometry
            {
                Center = new Point(25, 25),
                RadiusX = 25,
                RadiusY = 25
            };
        }
        else
        {
            ProfileAvatarImage.IsVisible = false;
            ProfileAvatarPlaceholder.IsVisible = true;
        }
    }

    private void UpdateSessionIndicator(bool runReady)
    {
        MasterRunButton.IsEnabled = true;
        MasterRunButton.Opacity = 1.0;
        MasterRunButton.Text = runReady ? "Serileri Başlat" : "Giriş Gerekli";
    }

    private async Task RefreshSessionUiAsync()
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
    }

    private void OnStatusTimerTick(object? sender, EventArgs e)
    {
        bool isRunning = GetIsRunInProgress();
        RunButtonsContainer.IsVisible = !isRunning;
        StopServiceButton.IsVisible = isRunning;

        ApplyMessageEditorMode(isRunning);

        UpdateStatus();
    }

    private void PersistMessageText()
    {
        if (_suppressMessagePersist)
            return;

        var text = _messageDraft;
        if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(MessageEditor.Text))
            text = MessageEditor.Text;

        _settingsService.SetMessageText(text ?? string.Empty);
    }

    private void SetMessageEditorText(string text)
    {
        _messageDraft = text;

        if (string.Equals(MessageEditor.Text, text, StringComparison.Ordinal))
            return;

        _suppressMessagePersist = true;
        try
        {
            MessageEditor.Text = text;
        }
        finally
        {
            _suppressMessagePersist = false;
        }
    }

    private void ApplyMessageEditorMode(bool isRunning)
    {
        var isRandomized = _settingsService.GetRandomizeNormalMessages();
        MessageEditor.IsEnabled = !isRunning && !isRandomized;
        MessageEditor.Opacity = isRunning ? 0.6 : 1.0;
    }

    private async Task CheckStartupPopupAsync()
    {
#if ANDROID
        if (_isCheckingForUpdates) return;
        _isCheckingForUpdates = true;
#endif
        try
        {
            if (!_isAppInForeground) return;
            string currentVersion = AppInfo.Current.VersionString;

            string lastAppSeen = Preferences.Default.Get("LastAppVersionSeen", string.Empty);
            if (string.IsNullOrEmpty(lastAppSeen) || lastAppSeen != currentVersion)
            {
                Preferences.Default.Set("LastAppVersionSeen", currentVersion);
                await MainThread.InvokeOnMainThreadAsync(async () =>
                    await Navigation.PushModalAsync(new AboutPopupPage(
                        "Seri Bot'a Hoş Geldiniz", currentVersion, string.Empty, false)));
            }
        }
        catch { }
#if ANDROID
        finally { _isCheckingForUpdates = false; }
#endif
    }

    private void LoadSettings()
    {
        if (!_messageSettingsLoaded)
        {
            SetMessageEditorText(_settingsService.GetMessageText());
            _messageSettingsLoaded = true;
        }

        ApplyMessageEditorMode(GetIsRunInProgress());
    }

    private void UpdateStatus()
    {
        var history = _settingsService.GetRunHistory();
        var latestResult = history.FirstOrDefault();
        var currentEnabledFriends = _settingsService.GetEnabledFriends();

        int totalFriends = currentEnabledFriends.Count;
        int sentToday = 0;
        int remainingToday = totalFriends;
        float progressFraction = 0f;

        if (latestResult != null && latestResult.RunTime.Date == DateTime.Today)
        {
            sentToday = latestResult.FriendResults.Count(r => r.Success);
            remainingToday = Math.Max(0, totalFriends - sentToday);
            progressFraction = totalFriends > 0 ? (float)sentToday / totalFriends : 0f;
        }

        OverviewSentLabel.Text = sentToday.ToString();
        OverviewSuccessLabel.Text = totalFriends > 0 ? $"%{(int)(progressFraction * 100)}" : "--";
        OverviewRemainingLabel.Text = remainingToday.ToString();

        OverviewProgressLabel.Text = $"{sentToday}/{totalFriends}";
        _normalProgressDrawable.Progress = progressFraction;
        _normalProgressDrawable.IsDarkTheme = Application.Current?.RequestedTheme == AppTheme.Dark;
        OverviewProgressGraphicsView.Invalidate();
    }

    private void OnMessageChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressMessagePersist) return;
        _messageDraft = e.NewTextValue ?? string.Empty;
        _settingsService.SetMessageText(_messageDraft);
    }

    private void OnMessageUnfocused(object? sender, FocusEventArgs e) => PersistMessageText();
    private void OnMessageCompleted(object? sender, EventArgs e) => PersistMessageText();

    private async void OnMasterRunClicked(object? sender, EventArgs e)
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        if (!runReady)
        {
            await Navigation.PushAsync(new LoginPage());
            return;
        }

        var friends = _settingsService.GetEnabledFriends();
        if (friends.Count == 0)
        {
            await DisplayAlert("Arkadaş Yok", "Önce arkadaş listenize kişi ekleyin.", "Tamam");
            return;
        }

#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (TiktokStreakSaver.Platforms.Android.StreakScheduler.RunNow(context))
        {
            await DisplayAlert("Başlatıldı", "Seriler atılmaya başlandı.", "Tamam");
        }
#endif
    }

    private void OnStopServiceClicked(object? sender, EventArgs e)
    {
#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.StopService(context);
#endif
    }

    private void OnRefreshing(object? sender, EventArgs e)
    {
        UpdateRunSummary();
        MainRefreshView.IsRefreshing = false;
    }

    private void UpdateRunSummary()
    {
        var completedRuns = _settingsService.GetRunHistory().Count(run => run.Success);
        RunSummaryLabel.Text = "Başarıyla tamamlanan çalışma";
        TotalRunsLabel.Text = completedRuns.ToString();
    }

    private async void OnTipsBadgeTapped(object? sender, TappedEventArgs e)
    {
        await Navigation.PushModalAsync(new StreakTipsPage());
    }

}
