# Proje Planı: Windows Screen Time (WindowScreenTime)

## 1. Proje Özeti
Windows 11 üzerinde arka planda (Sistem Tepsisi / System Tray) çok düşük kaynak tüketimiyle çalışan, kullanıcının **aktif**, **boşta (idle)** ve **uykuda** geçen sürelerini takip eden bağımsız bir masaüstü uygulaması.

> Not (Kasım 2026): İlk planda yer alan "Windows Olay Günlüğü'nden geçmiş aktarımı" kaldırıldı (GitHub issue #3). Olay Günlüğü kilitli / ekranı kapalı / boşta geçen zamanı ayırt edemediği için istatistikleri bozuyordu; uygulama yalnızca kendi ölçtüğü verileri kullanır.

---

## 2. Teknoloji Yığını (Tech Stack)
- **Dil & Platform:** C# / .NET 8.0 (`net8.0-windows`), harici NuGet paketi yok
- **Arayüz (UI):** WPF — Koyu, Açık ve Windows temasına uyan Sistem teması
- **Sistem Tepsisi (Tray Icon):** yerel `System.Windows.Forms.NotifyIcon`
- **Depolama:** `%LocalAppData%\WindowScreenTime` altında JSON dosyaları (`usage_history.json`, `settings.json`); her ikisi de önce geçici dosyaya yazılıp sonra yerine konur
- **Windows API (P/Invoke):**
  - `user32.dll -> GetLastInputInfo`: Klavye ve fareye en son ne zaman dokunulduğunu ölçmek için.
  - Oturum kilidi, ekranın açılıp kapanması ve uyku/uyanma bildirimleri (`PowerNotificationListener`).
- **Başlangıçta çalıştırma:** Kullanıcının Başlangıç klasörüne `IShellLink` ile oluşturulan kısayol (Registry `Run` anahtarı, komut dosyası veya Görev Zamanlayıcı kullanılmaz)

---

## 3. Temel Özellikler

### A. Arka Plan Takip Motoru (Tracking Engine)
1. **Aktif / Boşta (Idle) Ayrımı:**
   - Her 10 saniyede bir `GetLastInputInfo` kontrol edilir.
   - Kullanıcı belirlenen süre boyunca klavye veya fare kullanmadıysa süre **Boşta** sayılır.
2. **Uyku, Kilit ve Ekran Kapalı:**
   - Bilgisayar uykuya geçtiğinde, kilitlendiğinde veya ekran kapandığında zamanlayıcı tamamen durur; bu süre **Uykuda** olarak yazılır. Boştayken ve ekran kapalıyken diske düzenli yazma yapılmaz.
3. **Gece Yarısı Geçişi (00:00 Split):**
   - Bilgisayar gece 00:00'ı geçerek açık kalırsa, süre günlere doğru şekilde bölünür.

### B. Masaüstü Arayüzü
1. **Özet kartları:** Bugünkü aktif süre (ve günlük hedefin yüzdesi), 7 / 30 günlük ortalama, ilk açılış ve son aktiflik saati.
2. **Grafik:** Son 7 / 14 / 30 günün Aktif, Boşta ve Uykuda süreleri; günlük hedef çizgisi.
3. **Günlük Geçmiş tablosu:** Son 30 gün veya seçilen ay; sütun başlığına tıklayarak sıralama; CSV olarak dışa aktarma.
4. **Ayarlar penceresi:** Windows ile başlat, boşta sayma süresi, mola hatırlatıcısı, günlük hedef, tema; Verileri Yedekle / Geri Yükle.
5. **Hakkında penceresi:** Sürüm bilgisi, güncelleme kontrolü (GitHub, SHA-256 doğrulamalı), veri klasörü.
6. **Sistem tepsisi:** Pencere kapatılınca uygulama tepside çalışmaya devam eder; menüden mola hatırlatıcısı susturulabilir.

---

## 4. Klasör ve Dosya Yapısı
```text
WindowScreenTime/
├── WindowScreenTime.csproj
├── App.xaml / App.xaml.cs         # Tek örnek kontrolü, tepsi simgesi, kaldırma (--uninstall)
├── Models/
│   ├── DailyUsage.cs              # Günlük kayıt (tarih, aktif / boşta / uyku saniyeleri, ilk açılış, son aktiflik)
│   ├── AppSettings.cs             # Kullanıcı ayarları
│   └── BackupData.cs              # Yedek dosyası biçimi
├── Services/
│   ├── IdleDetector.cs            # GetLastInputInfo sarmalayıcısı
│   ├── PowerNotificationListener.cs # Kilit / ekran / uyku bildirimleri
│   ├── UsageTrackerService.cs     # Zamanlayıcı ve süre hesaplama
│   ├── DataStorageService.cs      # JSON kayıt, yedekleme ve geri yükleme
│   ├── StartupShortcutService.cs  # Başlangıç klasörü kısayolu
│   ├── InstanceSignals.cs         # İkinci açılışta pencereyi öne getirme, kurulumda kapatma
│   ├── CsvExportService.cs        # CSV dışa aktarma
│   ├── ThemeService.cs            # Tema seçimi
│   └── UpdateService.cs           # GitHub üzerinden güncelleme
├── Themes/                        # Dark.xaml, Light.xaml
├── Views/                         # MainWindow, SettingsWindow, AboutWindow, RestoreConfirmWindow
└── Installer/                     # Kurulum sihirbazı (WindowScreenTime_Setup.exe)
```
