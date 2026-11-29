using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Microsoft.Win32;
using WindowScreenTime.Services;
using WindowScreenTime.Views;
using Forms = System.Windows.Forms;

namespace WindowScreenTime;

public partial class App : System.Windows.Application
{
    private const string MutexName = @"Global\WindowScreenTime_SingleInstance_Mutex";
    private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WindowScreenTime";

    /// <summary>Kullanıcının gördüğü ad (exe, klasör, kayıt defteri gibi teknik adlar boşluksuz kalır).</summary>
    public const string DisplayName = "Windows Screen Time";

    private Mutex? _instanceMutex;
    private InstanceSignals? _instanceSignals;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ToolStripMenuItem? _todayStatusMenuItem;
    private Icon? _trayIconHandle;

    public DataStorageService Storage { get; private set; } = null!;
    public UsageTrackerService Tracker { get; private set; } = null!;
    public bool IsExiting { get; private set; }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            RunUninstaller();
            Shutdown();
            return;
        }

        bool startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        _instanceMutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            // Uygulama zaten çalışıyor. Kullanıcı kısayola tıkladıysa çalışan örneğin penceresini öne
            // getir; Windows ile otomatik başlatmada (--minimized) sessizce çık. Çalışan örnek eski bir
            // sürümse (sinyali dinlemiyorsa) eskisi gibi bilgi kutusu göster.
            _instanceMutex.Dispose();
            _instanceMutex = null;
            if (!startMinimized && !InstanceSignals.SignalShowWindow())
            {
                System.Windows.MessageBox.Show(
                    $"{DisplayName} zaten arka planda (Sistem Tepsisinde) çalışıyor.",
                    DisplayName,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            Shutdown();
            return;
        }

        _instanceSignals = new InstanceSignals(
            onShowRequested: () => Dispatcher.InvokeAsync(ShowDashboardWindow),
            onExitRequested: () => Dispatcher.InvokeAsync(() =>
            {
                if (!IsExiting) ExitApplication();
            }));

        Storage = new DataStorageService();
        // Eski sürümlerin Başlangıç klasörüne koyduğu .cmd dosyasını (oturum açılışında komut penceresi
        // gösteriyordu) kısayola çevir; kısayolun hedefi silinmişse onar.
        StartupShortcutService.MigrateAndRepair();
        ThemeService.Apply(Storage.Settings.Theme);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        Tracker = new UsageTrackerService(Storage);
        Tracker.StatsUpdated += OnTrackerStatsUpdated;
        Tracker.BreakReminderDue += OnBreakReminderDue;
        Tracker.DailyGoalReached += OnDailyGoalReached;

        InitializeTrayIcon();
        Tracker.Start();

        var mainWindow = new MainWindow(Storage, Tracker);
        MainWindow = mainWindow;

        if (!startMinimized)
        {
            mainWindow.Show();
        }
    }

    private static void RunUninstaller()
    {
        var confirm = System.Windows.MessageBox.Show(
            $"{DisplayName} uygulamasını bilgisayarınızdan kaldırmak istediğinize emin misiniz?\n\n(Not: Geçmiş kullanım verileriniz silinmez, korunur.)",
            $"{DisplayName} Kaldırma Sihirbazı",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            // Açık olan WindowScreenTime'dan önce düzgün kapanmasını iste (son kullanım süresi kaydedilir),
            // kapanmazsa zorla kapat.
            InstanceSignals.SignalExit();
            int currentPid = Environment.ProcessId;
            foreach (var proc in Process.GetProcessesByName("WindowScreenTime"))
            {
                if (proc.Id != currentPid)
                {
                    try
                    {
                        if (!proc.WaitForExit(5000))
                        {
                            proc.Kill();
                            proc.WaitForExit(2000);
                        }
                    }
                    catch { }
                }
            }

            // Kısayolları temizle: yeni ("Windows Screen Time.lnk") ve 1.5.x öncesi ("WindowScreenTime.lnk") adlar
            foreach (string dir in new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs)
            })
            {
                foreach (string name in new[] { DisplayName + ".lnk", "WindowScreenTime.lnk" })
                {
                    string lnk = Path.Combine(dir, name);
                    if (File.Exists(lnk)) File.Delete(lnk);
                }
            }

            // Başlangıç klasöründeki kısayol (.lnk) ve eski sürümlerden kalan .cmd dosyası
            StartupShortcutService.SetEnabled(false);

            // Program Ekle/Kaldır kaydını sil
            Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, throwOnMissingSubKey: false);

            string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WindowScreenTime");

            System.Windows.MessageBox.Show(
                $"{DisplayName} başarıyla kaldırıldı.",
                DisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            if (Directory.Exists(installDir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/C timeout /t 2 /nobreak > NUL & rmdir /s /q \"{installDir}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Kaldırma sırasında hata oluştu:\n{ex.Message}",
                DisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void InitializeTrayIcon()
    {
        _trayIconHandle = CreateModernTrayIcon();

        var contextMenu = new Forms.ContextMenuStrip();
        _todayStatusMenuItem = new Forms.ToolStripMenuItem("Bugün: 0 dk")
        {
            Enabled = false
        };

        var openItem = new Forms.ToolStripMenuItem("Kontrol Panelini Aç");
        openItem.Click += (_, _) => ShowDashboardWindow();

        var settingsItem = new Forms.ToolStripMenuItem("Ayarlar");
        settingsItem.Click += (_, _) => ShowSettingsWindow();

        var aboutItem = new Forms.ToolStripMenuItem("Hakkında");
        aboutItem.Click += (_, _) => ShowAboutWindow();

        var exitItem = new Forms.ToolStripMenuItem("Tamamen Çıkış Yap");
        exitItem.Click += (_, _) => ExitApplication();

        // Mola hatırlatıcısını susturma (ör. toplantı / ekran paylaşımı sırasında)
        var breakMenu = new Forms.ToolStripMenuItem("Mola hatırlatıcısı");
        var muteHourItem = new Forms.ToolStripMenuItem("1 saat sustur");
        muteHourItem.Click += (_, _) => Tracker.MuteBreakReminderUntil(DateTime.Now.AddHours(1));
        var muteTodayItem = new Forms.ToolStripMenuItem("Bugünlük sustur");
        muteTodayItem.Click += (_, _) => Tracker.MuteBreakReminderUntil(DateTime.Today.AddDays(1));
        var unmuteItem = new Forms.ToolStripMenuItem("Susturmayı kaldır");
        unmuteItem.Click += (_, _) => Tracker.MuteBreakReminderUntil(null);
        breakMenu.DropDownItems.Add(muteHourItem);
        breakMenu.DropDownItems.Add(muteTodayItem);
        breakMenu.DropDownItems.Add(unmuteItem);

        // Menü her açılışta güncel durumu gösterir
        contextMenu.Opening += (_, _) =>
        {
            bool reminderOn = Storage.Settings.BreakReminderMinutes > 0;
            DateTime? mutedUntil = Tracker.BreakReminderMutedUntil;
            breakMenu.Enabled = reminderOn;
            breakMenu.Text = !reminderOn
                ? "Mola hatırlatıcısı (kapalı)"
                : mutedUntil.HasValue
                    ? $"Mola hatırlatıcısı (susturuldu: {FormatMuteEnd(mutedUntil.Value)})"
                    : "Mola hatırlatıcısı";
            unmuteItem.Enabled = mutedUntil.HasValue;
        };

        contextMenu.Items.Add(_todayStatusMenuItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(openItem);
        contextMenu.Items.Add(settingsItem);
        contextMenu.Items.Add(aboutItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(breakMenu);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(exitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIconHandle,
            Visible = true,
            Text = $"{DisplayName} - Bugün: 0 dk",
            ContextMenuStrip = contextMenu
        };

        _notifyIcon.DoubleClick += (_, _) => ShowDashboardWindow();
        UpdateTrayTooltip();
    }

    private void OnBreakReminderDue(TimeSpan continuousActive)
    {
        Dispatcher.InvokeAsync(() =>
        {
            string duration = Models.DailyUsage.FormatDuration((long)continuousActive.TotalSeconds);
            _notifyIcon?.ShowBalloonTip(
                8000,
                "Mola zamanı",
                $"{duration} kesintisiz çalıştınız. Kısa bir ara verip gözlerinizi dinlendirin.",
                Forms.ToolTipIcon.Info);
        });
    }

    private static string FormatMuteEnd(DateTime until) =>
        until >= DateTime.Today.AddDays(1) && until.TimeOfDay == TimeSpan.Zero
            ? "gün sonuna kadar"
            : $"{until:HH:mm} saatine kadar";

    private void OnDailyGoalReached(TimeSpan todayActive)
    {
        Dispatcher.InvokeAsync(() =>
        {
            string goal = Models.DailyUsage.FormatDuration(Storage.Settings.DailyGoalMinutes * 60L);
            string active = Models.DailyUsage.FormatDuration((long)todayActive.TotalSeconds);
            _notifyIcon?.ShowBalloonTip(
                10000,
                "Günlük hedefe ulaşıldı",
                $"Bugün {active} aktif kullandınız (hedef: {goal}). Günü kapatmayı düşünebilirsiniz.",
                Forms.ToolTipIcon.Info);
        });
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
        {
            Dispatcher.InvokeAsync(ThemeService.ReapplyIfFollowingSystem);
        }
    }

    private void OnTrackerStatsUpdated()
    {
        Dispatcher.InvokeAsync(UpdateTrayTooltip);
    }

    private void UpdateTrayTooltip()
    {
        if (_notifyIcon == null) return;

        var today = Tracker.GetTodayUsage();
        string statusText = $"Bugün: {today.ActiveFormatted}";
        string fullTip = $"{DisplayName}\n{statusText}";

        if (fullTip.Length >= 63)
            fullTip = fullTip[..62];

        _notifyIcon.Text = fullTip;
        if (_todayStatusMenuItem != null)
        {
            _todayStatusMenuItem.Text = $"Bugün Aktif: {today.ActiveFormatted}";
        }
    }

    public void ShowDashboardWindow()
    {
        if (MainWindow == null)
        {
            MainWindow = new MainWindow(Storage, Tracker);
        }

        if (!MainWindow.IsVisible)
        {
            MainWindow.Show();
        }

        if (MainWindow.WindowState == WindowState.Minimized)
        {
            MainWindow.WindowState = WindowState.Normal;
        }

        MainWindow.Activate();
        MainWindow.Focus();
    }

    private AboutWindow? _aboutWindow;

    /// <summary>
    /// Hakkında penceresini açar (tek örnek). Ana pencere görünürse onun ortasında, değilse
    /// (tepsi menüsünden açıldığında) ekranın ortasında ve en üstte açılır.
    /// </summary>
    public void ShowAboutWindow()
    {
        if (_aboutWindow != null)
        {
            _aboutWindow.Activate();
            return;
        }

        _aboutWindow = new AboutWindow(Storage.DataDirectory);
        _aboutWindow.Closed += (_, _) => _aboutWindow = null;

        if (MainWindow != null && MainWindow.IsVisible && MainWindow.WindowState != WindowState.Minimized)
        {
            _aboutWindow.Owner = MainWindow;
            _aboutWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            _aboutWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            _aboutWindow.ShowInTaskbar = true;
        }

        _aboutWindow.Show();
        _aboutWindow.Activate();
    }

    private SettingsWindow? _settingsWindow;

    /// <summary>Ayarlar penceresini açar (tek örnek), Hakkında penceresiyle aynı yerleşim kurallarıyla.</summary>
    public void ShowSettingsWindow()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(Storage, Tracker,
            onSettingsChanged: () => (MainWindow as Views.MainWindow)?.RefreshDashboard());
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;

        if (MainWindow != null && MainWindow.IsVisible && MainWindow.WindowState != WindowState.Minimized)
        {
            _settingsWindow.Owner = MainWindow;
            _settingsWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            _settingsWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            _settingsWindow.ShowInTaskbar = true;
        }

        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    public void ShowMinimizedNotificationOnce()
    {
        _notifyIcon?.ShowBalloonTip(
            2500,
            DisplayName,
            "Uygulama arka planda süre takibine devam ediyor.",
            Forms.ToolTipIcon.Info);
    }

    public void ExitApplication()
    {
        IsExiting = true;
        _instanceSignals?.Dispose();
        _instanceSignals = null;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        Tracker.BreakReminderDue -= OnBreakReminderDue;
        Tracker.DailyGoalReached -= OnDailyGoalReached;
        Tracker.StatsUpdated -= OnTrackerStatsUpdated;
        Tracker.Dispose();

        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        if (_trayIconHandle != null)
        {
            DestroyIcon(_trayIconHandle.Handle);
            _trayIconHandle.Dispose();
            _trayIconHandle = null;
        }

        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();

        Shutdown();
    }

    private static Icon CreateModernTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var bgBrush = new LinearGradientBrush(
            new Rectangle(2, 2, 28, 28),
            Color.FromArgb(56, 189, 248),
            Color.FromArgb(99, 102, 241),
            45f);

        g.FillEllipse(bgBrush, 2, 2, 28, 28);

        using var innerBrush = new SolidBrush(Color.FromArgb(20, 22, 27));
        g.FillEllipse(innerBrush, 6, 6, 20, 20);

        using var handPen = new Pen(Color.FromArgb(56, 189, 248), 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawLine(handPen, 16, 16, 16, 10);
        g.DrawLine(handPen, 16, 16, 21, 18);

        IntPtr hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }
}
