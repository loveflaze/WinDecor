using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using WinDecor.Core;
using WinDecor.Effects;
using WinDecor.UI;
using WinDecor.Widgets;

namespace WinDecor
{
    public partial class App : Application
    {
        public static App Instance { get; private set; } = null!;
        public static AppSettings Settings { get; private set; } = new AppSettings();

        internal SnowManager Snow { get; private set; } = null!;
        internal TaskbarStyler Taskbar { get; private set; } = null!;
        internal WidgetManager Widgets { get; private set; } = null!;

        private TrayIcon? _tray;
        private SettingsWindow? _settingsWindow;
        private Mutex? _mutex;
        private DispatcherTimer? _minuteTimer;
        private bool _started;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Только одна копия приложения
            _mutex = new Mutex(true, "WinDecor_SingleInstance_Mutex", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("WinDecor уже запущен — ищите значок снежинки в трее (возле часов).",
                    "WinDecor", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            base.OnStartup(e);
            Instance = this;
            _started = true;

            DispatcherUnhandledException += OnUnhandledException;

#pragma warning disable WPF0001
            ThemeMode = ThemeMode.Dark; // Fluent-оформление в стиле Windows 11
#pragma warning restore WPF0001

            bool firstRun = !AppSettings.Exists;
            Settings = AppSettings.Load();

            Snow = new SnowManager();
            Taskbar = new TaskbarStyler();
            Widgets = new WidgetManager();
            _tray = new TrayIcon(this);

            ApplyAll();

            // Раз в минуту перепроверяем «зиму» (вдруг наступило 1 декабря)
            _minuteTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _minuteTimer.Tick += (_, _) => Snow.Apply(Settings);
            _minuteTimer.Start();

            if (firstRun)
            {
                Settings.Save();
                ShowSettings();
            }
        }

        /// <summary>Применить текущие настройки ко всем модулям.</summary>
        public void ApplyAll()
        {
            Snow.Apply(Settings);
            Taskbar.Apply(Settings);
            Widgets.Apply(Settings);
        }

        public void ShowSettings()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(this);
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
                _settingsWindow.Show();
            }
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
        }

        public void Quit()
        {
            Shutdown();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_started) try
            {
                Settings.SaveNow();
                Taskbar?.Restore();
                Snow?.Stop();
                _tray?.Dispose();
            }
            catch { /* выходим в любом случае */ }
            _mutex?.Dispose();
            base.OnExit(e);
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                File.AppendAllText(Path.Combine(AppSettings.Folder, "error.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
            }
            catch { }
            MessageBox.Show("Произошла ошибка:\n\n" + e.Exception.Message +
                            "\n\nПодробности записаны в %AppData%\\WinDecor\\error.log",
                "WinDecor", MessageBoxButton.OK, MessageBoxImage.Warning);
            e.Handled = true;
        }
    }
}
