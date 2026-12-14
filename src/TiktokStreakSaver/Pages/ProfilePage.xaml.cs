using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class ProfilePage : ContentPage
{
    private readonly SessionService _sessionService;
    private readonly SettingsService _settingsService;
    private int _versionClickCount = 0;
    private bool _suppressToggled = false;

    public ProfilePage()
    {
        InitializeComponent();
        _sessionService = new SessionService();
        _settingsService = new SettingsService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));

        LoadProfileData();
        LoadSettings();
    }

    private void LoadProfileData()
    {
        ProfileNameLabel.Text = _sessionService.GetDisplayName() ?? "Misafir";
        ProfileHandleLabel.Text = "@tiktok_kullanici";

        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfileAvatarImage.Source = ImageSource.FromFile(photoPath);
            ProfileAvatarImage.IsVisible = true;
            ProfileAvatarPlaceholder.IsVisible = false;
        }
        else
        {
            ProfileAvatarImage.IsVisible = false;
            ProfileAvatarPlaceholder.IsVisible = true;
        }
    }

    private void LoadSettings()
    {
        _suppressToggled = true;

        DarkModeSwitch.IsToggled = Application.Current?.UserAppTheme == AppTheme.Dark;
        SchedulingSwitch.IsToggled = _settingsService.IsScheduled();

        RandomizeMessagesSwitch.IsToggled = _settingsService.GetRandomizeNormalMessages();
        SkipUnreachableSwitch.IsToggled = _settingsService.GetSkipUnreachableUsers();
        SendOnBatteryLowSwitch.IsToggled = _settingsService.GetSendOnBatteryLow();
        UpdateScheduleUI();

        VersionLabel.Text = $"Versiyon {AppInfo.Current.VersionString}";

        _suppressToggled = false;
    }

    private void UpdateScheduleUI()
    {
        ScheduleConfigPanel.IsVisible = _settingsService.IsScheduled();
        bool useFixed = _settingsService.GetUseFixedTime();

        // Highlight active mode
        IntervalModeBorder.Stroke = !useFixed ? (Color)Application.Current!.Resources["Primary"] : Colors.Transparent;
        FixedTimeModeBorder.Stroke = useFixed ? (Color)Application.Current!.Resources["Primary"] : Colors.Transparent;

        IntervalSettingsPanel.IsVisible = !useFixed;
        FixedTimeSettingsPanel.IsVisible = useFixed;

        IntervalLabel.Text = _settingsService.GetIntervalHours().ToString();
        ScheduleTimePicker.Time = new TimeSpan(_settingsService.GetFixedTimeHour(), _settingsService.GetFixedTimeMinute(), 0);
    }

    private void OnDarkModeToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggled) return;
        if (Application.Current != null)
        {
            Application.Current.UserAppTheme = e.Value ? AppTheme.Dark : AppTheme.Light;
        }
    }

    private void OnSchedulingToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggled) return;
        _settingsService.SetScheduled(e.Value);
        UpdateScheduleUI();

#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (e.Value)
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        else
            TiktokStreakSaver.Platforms.Android.StreakScheduler.CancelSchedule(context);
#endif
    }

    private void OnIntervalModeSelected(object? sender, EventArgs e)
    {
        _settingsService.SetUseFixedTime(false);
        UpdateScheduleUI();
        NotifyScheduleChanged();
    }

    private void OnFixedTimeModeSelected(object? sender, EventArgs e)
    {
        _settingsService.SetUseFixedTime(true);
        UpdateScheduleUI();
        NotifyScheduleChanged();
    }

    private void OnDecreaseIntervalClicked(object? sender, EventArgs e)
    {
        int current = _settingsService.GetIntervalHours();
        if (current > 1)
        {
            _settingsService.SetIntervalHours(current - 1);
            IntervalLabel.Text = (current - 1).ToString();
            NotifyScheduleChanged();
        }
    }

    private void OnIncreaseIntervalClicked(object? sender, EventArgs e)
    {
        int current = _settingsService.GetIntervalHours();
        if (current < 23)
        {
            _settingsService.SetIntervalHours(current + 1);
            IntervalLabel.Text = (current + 1).ToString();
            NotifyScheduleChanged();
        }
    }

    private void OnFixedTimeChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TimePicker.Time)) return;
        var time = ScheduleTimePicker.Time;
        _settingsService.SetFixedTimeHour(time.Hours);
        _settingsService.SetFixedTimeMinute(time.Minutes);
        NotifyScheduleChanged();
    }

    private void NotifyScheduleChanged()
    {
        if (!_settingsService.IsScheduled()) return;
#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
#endif
    }

    private void OnRandomizeMessagesToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggled) return;
        _settingsService.SetRandomizeNormalMessages(e.Value);
    }

    private void OnSkipUnreachableToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggled) return;
        _settingsService.SetSkipUnreachableUsers(e.Value);
    }

    private void OnSendOnBatteryLowToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggled) return;
        _settingsService.SetSendOnBatteryLow(e.Value);
    }

    private async void OnAboutClicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new AboutPopupPage(
            "Streak Saver", AppInfo.Current.VersionString, string.Empty, false));
    }

    private async void OnDeveloperPageClicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new DeveloperPage());
    }

    private async void OnVersionLabelTapped(object? sender, EventArgs e)
    {
        _versionClickCount++;
        if (_versionClickCount >= 5)
        {
            _versionClickCount = 0;
            await Navigation.PushModalAsync(new DebugPage());
        }
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Oturumu Kapat", "TikTok oturumunuz temizlenecek. Tekrar giriş yapmanız gerekir.", "Kapat", "Vazgeç");
        if (confirm)
        {
            _sessionService.ClearSession();
            await Navigation.PopToRootAsync();
        }
    }
}
