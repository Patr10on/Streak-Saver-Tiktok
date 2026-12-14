using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using System.Collections.ObjectModel;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class FriendsPage : ContentPage
{
    private readonly SettingsService _settingsService;
    public ObservableCollection<FriendConfig> Friends { get; set; } = new();

    public FriendsPage()
    {
        InitializeComponent();
        _settingsService = new SettingsService();
        FriendsCollectionView.ItemsSource = Friends;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadFriends();
    }

    private void OnRefreshing(object? sender, EventArgs e)
    {
        LoadFriends();
        MainRefreshView.IsRefreshing = false;
    }

    private async void OnFriendsBackupClicked(object? sender, EventArgs e)
    {
        var action = await DisplayActionSheet("Arkadaş Listesi", "Vazgeç", null, "JSON Dışa Aktar", "Yedekten Geri Yükle", "Dosyadan İçe Aktar");

        if (action == "JSON Dışa Aktar")
        {
            var path = Path.Combine(FileSystem.CacheDirectory, $"streak-friends-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            await File.WriteAllTextAsync(path, _settingsService.ExportFriendsJson());
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Arkadaş Listesi Yedeği",
                File = new ShareFile(path, "application/json")
            });
        }
        else if (action == "Yedekten Geri Yükle")
        {
            if (_settingsService.TryRestoreFriendsBackup(out var error))
            {
                LoadFriends();
                await DisplayAlert("Geri Yüklendi", "Son otomatik yedek geri yüklendi.", "Tamam");
            }
            else
            {
                await DisplayAlert("Yedek Yok", error ?? "Yedek geri yüklenemedi.", "Tamam");
            }
        }
        else if (action == "Dosyadan İçe Aktar")
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Arkadaş listesi JSON dosyasını seç",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    [DevicePlatform.Android] = new[] { "application/json" },
                    [DevicePlatform.iOS] = new[] { "public.json" },
                    [DevicePlatform.WinUI] = new[] { ".json" }
                })
            });

            if (file == null) return;

            await using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();

            if (_settingsService.TryImportFriendsJson(json, out var error))
            {
                LoadFriends();
                await DisplayAlert("İçe Aktarıldı", "Arkadaş listesi başarıyla içe aktarıldı.", "Tamam");
            }
            else
            {
                await DisplayAlert("Dosya Geçersiz", error ?? "Arkadaş listesi içe aktarılamadı.", "Tamam");
            }
        }
    }

    private void LoadFriends()
    {
        var all = _settingsService.GetFriendsList();
        Friends.Clear();
        foreach (var friend in all)
        {
            Friends.Add(friend);
        }

        FriendsCountLabel.Text = $"{Friends.Count(f => f.IsEnabled)} aktif koruyucu";
    }

    private async void OnAddFriendClicked(object? sender, EventArgs e)
    {
        var username = await DisplayPromptAsync("Yeni Arkadaş", "TikTok kullanıcı adını girin (başında @ olmadan):", "Ekle", "İptal", "Kullanıcı Adı");

        if (string.IsNullOrWhiteSpace(username)) return;

        username = username.Trim().TrimStart('@');

        var displayName = await DisplayPromptAsync("Görünen Ad", "Arkadaşının adını gir (isteğe bağlı):", "Tamam", "Geç", "Ad");

        var friend = new FriendConfig
        {
            Username = username,
            DisplayName = string.IsNullOrEmpty(displayName) ? username : displayName,
            IsEnabled = true,
            Id = Guid.NewGuid().ToString()
        };

        // Attempt to fetch profile picture
        friend.ProfileImageUrl = await TikTokProfileService.GetProfilePictureUrlAsync(username);

        _settingsService.AddFriend(friend);
        LoadFriends();
    }

    private async void OnEditFriendClicked(object? sender, EventArgs e)
    {
        FriendConfig? friend = null;
        if (e is TappedEventArgs tapped && tapped.Parameter is FriendConfig f1) friend = f1;
        else if (sender is BindableObject bo && bo.BindingContext is FriendConfig f2) friend = f2;

        if (friend == null) return;

        var options = new string[] { "Adı Düzenle", "Özel Mesajı Düzenle", "Fotoğrafı Güncelle" };
        var action = await DisplayActionSheet("Düzenle", "Vazgeç", null, options);

        if (action == options[0])
        {
            var newName = await DisplayPromptAsync("Adı Düzenle", "Yeni görünen adı girin:", "Kaydet", "İptal", null, -1, null, friend.DisplayName);
            if (!string.IsNullOrEmpty(newName))
            {
                friend.DisplayName = newName;
                _settingsService.UpdateFriend(friend);
                LoadFriends();
            }
        }
        else if (action == options[1])
        {
            var newMsg = await DisplayPromptAsync("Özel Mesaj", "Bu arkadaşa gidecek özel mesaj:", "Kaydet", "İptal", null, -1, null, friend.CustomMessage);
            if (newMsg != null)
            {
                friend.CustomMessage = newMsg;
                _settingsService.UpdateFriend(friend);
                LoadFriends();
            }
        }
        else if (action == options[2])
        {
            friend.ProfileImageUrl = await TikTokProfileService.GetProfilePictureUrlAsync(friend.Username);
            _settingsService.UpdateFriend(friend);
            LoadFriends();
        }
    }

    private async void OnDeleteFriendClicked(object? sender, EventArgs e)
    {
        FriendConfig? friend = null;
        if (e is TappedEventArgs tapped && tapped.Parameter is FriendConfig f1) friend = f1;
        else if (sender is BindableObject bo && bo.BindingContext is FriendConfig f2) friend = f2;

        if (friend == null) return;

        bool confirm = await DisplayAlert("Sil", $"{friend.DisplayName} listenden silinsin mi?", "Sil", "Vazgeç");
        if (confirm)
        {
            _settingsService.RemoveFriend(friend.Id);
            LoadFriends();
        }
    }

    private void OnFriendEnabledToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is Switch sw && sw.BindingContext is FriendConfig friend)
        {
            if (friend.IsEnabled == e.Value) return;
            friend.IsEnabled = e.Value;
            _settingsService.UpdateFriend(friend);
            FriendsCountLabel.Text = $"{Friends.Count(f => f.IsEnabled)} aktif koruyucu";
        }
    }
}
