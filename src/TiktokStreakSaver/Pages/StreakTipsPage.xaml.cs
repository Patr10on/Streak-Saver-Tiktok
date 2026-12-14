namespace TiktokStreakSaver.Pages;

public partial class StreakTipsPage : ContentPage
{
    public StreakTipsPage()
    {
        InitializeComponent();
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
