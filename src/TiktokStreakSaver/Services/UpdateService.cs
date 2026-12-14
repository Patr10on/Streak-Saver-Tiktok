using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace TiktokStreakSaver.Services;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class GitHubAsset
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("browser_download_url")]
    public string BrowserDownloadUrl { get; set; } = string.Empty;

    [JsonPropertyName("size")]
    public long Size { get; set; }
}

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string TagName { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = string.Empty;

    [JsonPropertyName("assets")]
    public GitHubAsset[] Assets { get; set; } = [];
}

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class UpdateInfo
{
    public bool HasUpdate { get; set; }
    public string LatestVersion { get; set; } = string.Empty;
    public string Changelog { get; set; } = string.Empty;
    public string ReleaseUrl { get; set; } = string.Empty;
    public string? ApkDownloadUrl { get; set; }
    public string? ApkSha256Url { get; set; }
    public string? IpaDownloadUrl { get; set; }
}

/// <summary>
/// Checks the configured GitHub releases repository for updates.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class UpdateService
{
    private static readonly HttpClient HttpClient = new();
    public const string RepoOwner = "Patr10on";
    public const string RepoName = "Streak-Saver-Tiktok";
    public static readonly string RepositoryUrl = $"https://github.com/{RepoOwner}/{RepoName}";
    public static readonly string ReleasesUrl = $"{RepositoryUrl}/releases";
    private static readonly string ApiUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
    public static bool IsRepositoryConfigured =>
        !string.Equals(RepoOwner, "OWNER", StringComparison.Ordinal) &&
        !string.Equals(RepoName, "REPOSITORY", StringComparison.Ordinal);

    static UpdateService()
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "StreakSaver/1.0");
        HttpClient.Timeout = TimeSpan.FromSeconds(10);
    }

    public async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        if (!IsRepositoryConfigured)
            return null;

        try
        {
            var release = await HttpClient.GetFromJsonAsync<GitHubRelease>(ApiUrl);
            if (release == null || string.IsNullOrEmpty(release.TagName))
                return null;

            string remoteVersionStr = release.TagName.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? release.TagName.Substring(1)
                : release.TagName;

            if (Version.TryParse(remoteVersionStr, out var remoteVersion) &&
                Version.TryParse(AppInfo.Current.VersionString, out var localVersion))
            {
                var apkAsset = release.Assets.FirstOrDefault(a =>
                    a.Name.StartsWith("StreakSaver-", StringComparison.OrdinalIgnoreCase) &&
                    a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                    ?? release.Assets.FirstOrDefault(a =>
                        a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase));

                var ipaAsset = release.Assets.FirstOrDefault(a =>
                    a.Name.EndsWith(".ipa", StringComparison.OrdinalIgnoreCase));

                var shaAsset = apkAsset == null
                    ? null
                    : release.Assets.FirstOrDefault(a =>
                        a.Name.Equals($"{apkAsset.Name}.sha256", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.Equals($"{Path.GetFileNameWithoutExtension(apkAsset.Name)}.sha256", StringComparison.OrdinalIgnoreCase));

                // Only prompt when this platform has a release artifact (avoid Android-only updates on iOS).
#if IOS
                bool hasPlatformRelease = ipaAsset != null;
#else
                bool hasPlatformRelease = apkAsset != null;
#endif

                return new UpdateInfo
                {
                    HasUpdate = hasPlatformRelease && remoteVersion > localVersion,
                    LatestVersion = remoteVersionStr,
                    Changelog = release.Body,
                    ReleaseUrl = release.HtmlUrl,
                    ApkDownloadUrl = apkAsset?.BrowserDownloadUrl,
                    ApkSha256Url = shaAsset?.BrowserDownloadUrl,
                    IpaDownloadUrl = ipaAsset?.BrowserDownloadUrl
                };
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> DownloadApkAsync(
        string url,
        string version,
        IProgress<double> progress,
        CancellationToken cancellationToken = default,
        string? sha256Url = null)
    {
        try
        {
            string fileName = $"StreakSaver-{version}.apk";
            string destPath = Path.Combine(FileSystem.CacheDirectory, fileName);

            using var downloadClient = new HttpClient();
            downloadClient.DefaultRequestHeaders.Add("User-Agent", "StreakSaver/1.0");
            downloadClient.Timeout = TimeSpan.FromMinutes(10);

            using var response = await downloadClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            long totalBytes = response.Content.Headers.ContentLength ?? -1;
            long downloadedBytes = 0;

            using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

            byte[] buffer = new byte[8192];
            int bytesRead;
            while ((bytesRead = await contentStream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                downloadedBytes += bytesRead;
                if (totalBytes > 0)
                    progress.Report((double)downloadedBytes / totalBytes);
            }

            if (!string.IsNullOrWhiteSpace(sha256Url))
            {
                using var checksumResponse = await downloadClient.GetAsync(sha256Url, cancellationToken);
                checksumResponse.EnsureSuccessStatusCode();
                var checksumText = await checksumResponse.Content.ReadAsStringAsync(cancellationToken);
                var expected = new string(checksumText
                    .Trim()
                    .TakeWhile(char.IsAsciiHexDigit)
                    .ToArray());

                if (expected.Length != 64)
                    return null;

                await using var verifyStream = File.OpenRead(destPath);
                var actual = Convert.ToHexString(await SHA256.HashDataAsync(verifyStream, cancellationToken));

                if (!CryptographicOperations.FixedTimeEquals(
                        Convert.FromHexString(expected),
                        Convert.FromHexString(actual)))
                    return null;
            }

            return destPath;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> GetChangelogForVersionAsync(string version)
    {
        if (!IsRepositoryConfigured)
            return null;

        try
        {
            string tag = version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version : $"v{version}";
            string url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/tags/{tag}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", "TiktokStreakSaver/1.0");

            using var response = await HttpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;

            var release = await response.Content.ReadFromJsonAsync<GitHubRelease>();
            return string.IsNullOrWhiteSpace(release?.Body) ? null : release.Body;
        }
        catch
        {
            return null;
        }
    }
}
