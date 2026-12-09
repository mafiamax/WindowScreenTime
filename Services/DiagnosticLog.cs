using System.IO;
using System.Text;

namespace WindowScreenTime.Services;

/// <summary>
/// Takip durumundaki geçişleri (kilit, ekran, uyku, zamanlayıcı atlaması, Boşta'ya giriş/çıkış)
/// saatleriyle veri klasöründeki diagnostics.log dosyasına yazar. Yalnızca geçiş anlarında yazıldığı
/// için disk etkinliği çok azdır. Dosya 512 KB'ı aşınca diagnostics.old.log adıyla saklanır
/// ve yenisi başlatılır (en fazla ~1 MB yer kaplar).
/// </summary>
public static class DiagnosticLog
{
    private const long MaxFileBytes = 512 * 1024;
    private static readonly object Sync = new();
    private static string? _filePath;

    public static string? FilePath => _filePath;

    public static void Initialize(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "diagnostics.log");
    }

    public static void Write(string message)
    {
        string? path = _filePath;
        if (path == null)
            return;

        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}";

        lock (Sync)
        {
            try
            {
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxFileBytes)
                {
                    string oldPath = Path.Combine(info.DirectoryName!, "diagnostics.old.log");
                    File.Copy(path, oldPath, overwrite: true);
                    File.Delete(path);
                }

                File.AppendAllText(path, line, Encoding.UTF8);
            }
            catch
            {
                // Günlük yazılamazsa takibi etkilemesin
            }
        }
    }

    /// <summary>Süreyi günlükte okunaklı biçimde yazar (ör. "1 sa 05 dk 12 sn").</summary>
    public static string Format(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
            span = TimeSpan.Zero;
        if (span.TotalHours >= 1)
            return $"{(int)span.TotalHours} sa {span.Minutes:00} dk {span.Seconds:00} sn";
        if (span.TotalMinutes >= 1)
            return $"{span.Minutes} dk {span.Seconds:00} sn";
        return $"{span.Seconds} sn";
    }
}
