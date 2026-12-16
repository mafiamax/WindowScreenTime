using WindowScreenTime.Models;

namespace WindowScreenTime.Services;

/// <summary>
/// Günlük ortalama Aktif sürenin hangi günlerden hesaplanacağını belirleyen ortak kural. Üst karttaki
/// 7/30 günlük ortalama ve Günlük Geçmiş tablosunun özeti aynı kuralı kullanır; böylece birbirini tutar.
/// </summary>
public static class UsageAverages
{
    /// <summary>
    /// Ortalamaya girecek günleri seçer:
    /// - Aktif süresi olmayan günler (bilgisayar hiç kullanılmamış) katılmaz.
    /// - <paramref name="excludeWeekends"/> açıksa Cumartesi ve Pazar katılmaz.
    /// - Bugün henüz bitmediği için, ortalamaya girebilecek başka bir gün varsa katılmaz. Başka gün yoksa
    ///   (ör. uygulama yeni kuruldu) ortalama "0 dk" görünmesin diye bugün kullanılır.
    /// </summary>
    public static List<DailyUsage> SelectDays(IEnumerable<DailyUsage> days, bool excludeWeekends, DateTime today)
    {
        string todayKey = today.ToString("yyyy-MM-dd");
        var eligible = days
            .Where(d => d.ActiveSeconds > 0)
            .Where(d => !(excludeWeekends && d.IsWeekend))
            .ToList();

        if (eligible.Any(d => d.DateKey != todayKey))
            eligible.RemoveAll(d => d.DateKey == todayKey);

        return eligible;
    }

    public static long AverageActiveSeconds(IReadOnlyCollection<DailyUsage> days)
    {
        return days.Count == 0 ? 0 : (long)days.Average(d => d.ActiveSeconds);
    }
}
