using System.Net.Http;
using System.Text.RegularExpressions;

namespace TiktokStreakSaver.Services;

public class TikTokProfileService
{
    private static readonly HttpClient _httpClient = new HttpClient();

    public static async Task<string?> GetProfilePictureUrlAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;

        try
        {
            var url = $"https://www.tiktok.com/@{username.TrimStart('@')}";

            // Add a common User-Agent to avoid immediate block
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

            var html = await _httpClient.GetStringAsync(url);

            // Search for avatar URL in meta tags or script data
            // Typical pattern: "avatarLarger":"https://..."
            var match = Regex.Match(html, "\"avatarLarger\":\"([^\"]+)\"");
            if (match.Success)
            {
                var imgUrl = match.Groups[1].Value.Replace("\\u002F", "/");
                return imgUrl;
            }

            // Fallback to basic avatar
            match = Regex.Match(html, "\"avatarThumb\":\"([^\"]+)\"");
            if (match.Success)
            {
                return match.Groups[1].Value.Replace("\\u002F", "/");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"TikTok Profile fetch failed: {ex.Message}");
        }

        return null;
    }
}
