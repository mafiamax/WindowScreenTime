using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;

namespace WindowScreenTime.Services;

public static class UpdateService
{
    public const string RepoOwner = "mafiamax";
    public const string RepoName = "WindowScreenTime";
    public const string LatestReleaseApiUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
    public const string RepoHtmlUrl = $"https://github.com/{RepoOwner}/{RepoName}/releases";
    public const string SetupAssetName = "WindowScreenTime_Setup.exe";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("WindowScreenTime-Updater/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static string GetCurrentVersionString()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver == null) return "1.0.0";
        return $"{ver.Major}.{ver.Minor}.{Math.Max(0, ver.Build)}";
    }

    public static async Task CheckForUpdatesAsync(bool isManualCheck)
    {
        string currentVerStr = GetCurrentVersionString();
        Version currentVersion = Version.TryParse(currentVerStr, out var cv) ? cv : new Version(1, 0, 0);

        try
        {
            using var response = await Http.GetAsync(LatestReleaseApiUrl);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                if (isManualCheck)
                {
                    System.Windows.MessageBox.Show(
                        $"Kullandığınız sürüm güncel (v{currentVerStr}).\nGitHub üzerinde henüz daha yeni bir sürüm yayınlanmamış.",
                        "Windows Screen Time - Güncelleme Kontrolü",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                return;
            }

            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() ?? "" : "";
            string cleanTag = tagName.TrimStart('v', 'V').Trim();
            string releaseNotes = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() ?? "" : "";
            string htmlUrl = root.TryGetProperty("html_url", out var urlProp) ? urlProp.GetString() ?? RepoHtmlUrl : RepoHtmlUrl;

            // Yalnızca bu deponun sürüm sayfasından indirilen ve GitHub'ın SHA-256 özetini (digest) verdiği
            // kurulum dosyası otomatik çalıştırılır. Bu koşullar sağlanmazsa kullanıcı sürüm sayfasına yönlendirilir.
            string? downloadUrl = null;
            string? expectedSha256 = null;
            string allowedUrlPrefix = $"https://github.com/{RepoOwner}/{RepoName}/releases/download/";
            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsProp.EnumerateArray())
                {
                    string assetName = asset.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    string assetUrl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() ?? "" : "";
                    string digest = asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String
                        ? d.GetString() ?? ""
                        : "";

                    if (assetName.Equals(SetupAssetName, StringComparison.OrdinalIgnoreCase) &&
                        assetUrl.StartsWith(allowedUrlPrefix, StringComparison.OrdinalIgnoreCase) &&
                        digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = assetUrl;
                        expectedSha256 = digest["sha256:".Length..].Trim();
                        break;
                    }
                }
            }

            if (Version.TryParse(cleanTag, out var remoteVersion) && remoteVersion > currentVersion)
            {
                string cleanNotes = FormatReleaseNotesForDialog(releaseNotes);
                string notesSummary = string.IsNullOrWhiteSpace(cleanNotes)
                    ? ""
                    : $"\n\nSürüm Notları:\n{cleanNotes}";

                var ask = System.Windows.MessageBox.Show(
                    $"Yeni bir Windows Screen Time sürümü mevcut!\n\nMevcut Sürüm: v{currentVerStr}\nYeni Sürüm: v{remoteVersion}{notesSummary}\n\nŞimdi indirip güncellemek ister misiniz?",
                    "Windows Screen Time - Yeni Güncelleme Mevcut",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (ask == MessageBoxResult.Yes)
                {
                    if (!string.IsNullOrWhiteSpace(downloadUrl) && !string.IsNullOrWhiteSpace(expectedSha256))
                    {
                        await DownloadAndRunInstallerAsync(downloadUrl, expectedSha256, htmlUrl);
                    }
                    else
                    {
                        Process.Start(new ProcessStartInfo(htmlUrl) { UseShellExecute = true });
                    }
                }
            }
            else if (isManualCheck)
            {
                System.Windows.MessageBox.Show(
                    $"Windows Screen Time güncel!\nMevcut sürümünüz: v{currentVerStr}",
                    "Windows Screen Time - Güncelleme Kontrolü",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            if (isManualCheck)
            {
                System.Windows.MessageBox.Show(
                    $"GitHub üzerinden güncelleme kontrolü yapılırken bağlantı hatası oluştu:\n{ex.Message}",
                    "Windows Screen Time - Güncelleme Hatası",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }

    /// <summary>
    /// GitHub sürüm notunu (Markdown) standart mesaj kutusunda okunur hale getirir:
    /// başlık/kalın/kod işaretlerini ve bağlantı sözdizimini temizler, GitHub'ın otomatik
    /// "Full Changelog" satırını çıkarır ve uzun notları satır sınırında kısaltır.
    /// </summary>
    public static string FormatReleaseNotesForDialog(string? markdown, int maxLength = 600)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return "";

        var lines = new List<string>();
        foreach (string rawLine in markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine.TrimEnd();

            if (line.Contains("Full Changelog", StringComparison.OrdinalIgnoreCase))
                continue;

            line = Regex.Replace(line, @"<!--.*?-->", "");
            line = Regex.Replace(line, @"^\s{0,3}#{1,6}\s*", "");          // # Başlık
            line = Regex.Replace(line, @"!?\[([^\]]*)\]\([^)]*\)", "$1");  // [metin](adres) -> metin
            line = line.Replace("**", "").Replace("__", "").Replace("`", "");
            line = Regex.Replace(line, @"^(\s*)[*+]\s+", "$1- ");           // * madde -> - madde

            if (Regex.IsMatch(line, @"^\s*([-*_])\s*(\1\s*){2,}$"))         // --- ayırıcı
                continue;

            if (line.Length == 0 && (lines.Count == 0 || lines[^1].Length == 0))
                continue;

            lines.Add(line);
        }

        while (lines.Count > 0 && lines[^1].Length == 0)
            lines.RemoveAt(lines.Count - 1);

        string text = string.Join("\n", lines);
        if (text.Length <= maxLength)
            return text;

        int cut = text.LastIndexOf('\n', maxLength);
        return (cut > 0 ? text[..cut] : text[..maxLength]).TrimEnd() + "\n...";
    }

    private static async Task DownloadAndRunInstallerAsync(string downloadUrl, string expectedSha256, string releasePageUrl)
    {
        try
        {
            byte[] data = await Http.GetByteArrayAsync(downloadUrl);

            string actualSha256 = Convert.ToHexString(SHA256.HashData(data));
            bool looksLikeExe = data.Length > 2 && data[0] == (byte)'M' && data[1] == (byte)'Z';
            if (!looksLikeExe || !actualSha256.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                var open = System.Windows.MessageBox.Show(
                    "İndirilen güncelleme dosyası doğrulanamadı (SHA-256 özeti eşleşmiyor) ve çalıştırılmadı.\n\n" +
                    "Sürüm sayfasını tarayıcıda açıp güncellemeyi elle indirmek ister misiniz?",
                    "Windows Screen Time - Güncelleme Doğrulanamadı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (open == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(releasePageUrl) { UseShellExecute = true });
                }
                return;
            }

            string tempSetupPath = Path.Combine(Path.GetTempPath(), $"WindowScreenTime_Setup_{Guid.NewGuid():N}.exe");
            await File.WriteAllBytesAsync(tempSetupPath, data);

            Process.Start(new ProcessStartInfo
            {
                FileName = tempSetupPath,
                UseShellExecute = true
            });

            if (System.Windows.Application.Current is App app)
            {
                app.ExitApplication();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Güncelleme paketi indirilirken hata oluştu:\n{ex.Message}",
                App.DisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
