using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class PrivacyPage : ContentPage
{
    private static readonly string PolicyUrl = UpdateService.RepositoryUrl + "/blob/main/PRIVACY.md";
    private static readonly string IssuesUrl = UpdateService.RepositoryUrl + "/issues";

    public PrivacyPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnViewOnGitHubClicked(object? sender, EventArgs e)
    {
        if (!UpdateService.IsRepositoryConfigured)
        {
            await DisplayAlert("Repository Not Configured", "The public GitHub repository will be linked after it is created.", "OK");
            return;
        }

        try
        {
            await Launcher.OpenAsync(PolicyUrl);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Open Link", $"Could not open the link: {ex.Message}", "OK");
        }
    }

    private async void OnContactGitHubClicked(object? sender, EventArgs e)
    {
        if (!UpdateService.IsRepositoryConfigured)
        {
            await DisplayAlert("Repository Not Configured", "The public GitHub repository will be linked after it is created.", "OK");
            return;
        }

        try
        {
            await Launcher.OpenAsync(IssuesUrl);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Open Link", $"Could not open the link: {ex.Message}", "OK");
        }
    }
}
