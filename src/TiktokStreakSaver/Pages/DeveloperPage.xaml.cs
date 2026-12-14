namespace TiktokStreakSaver.Pages;

public partial class DeveloperPage : ContentPage
{
    public DeveloperPage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void OnAccountClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string url)
        {
            await DisplayAlert("Bağlantı açılamadı", "Hesap bağlantısı geçersiz.", "Tamam");
            return;
        }

        try
        {
            await Launcher.OpenAsync(url);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Bağlantı açılamadı", ex.Message, "Tamam");
        }
    }
}
