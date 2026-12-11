using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WinDecor.Core;

namespace WinDecor.Effects
{
    /// <summary>Управляет снегом на всех мониторах.</summary>
    internal sealed class SnowManager
    {
        private readonly List<SnowWindow> _windows = new();
        private readonly Stopwatch _clock = new();
        private readonly DispatcherTimer _checkTimer;
        private double _lastFrame;
        private bool _running;
        private AppSettings _s = new AppSettings();

        public SnowManager()
        {
            _checkTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _checkTimer.Tick += (_, _) => CheckFullscreen();
        }

        public static bool IsWinter(DateTime d) => d.Month == 12 || d.Month <= 2;

        public void Apply(AppSettings s)
        {
            _s = s;
            bool want = s.SnowEnabled && (!s.SnowOnlyInWinter || IsWinter(DateTime.Now));

            if (want && !_running) Start();
            else if (!want && _running) Stop();

            foreach (var w in _windows)
                w.Canvas.SetCount(s.SnowFlakes);
        }

        private void Start()
        {
            _running = true;
            CreateWindows();
            _clock.Restart();
            _lastFrame = 0;
            CompositionTarget.Rendering += OnRendering;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            _checkTimer.Start();
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            CompositionTarget.Rendering -= OnRendering;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _checkTimer.Stop();
            CloseWindows();
        }

        private void CreateWindows()
        {
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                var w = new SnowWindow(screen.Bounds);
                w.Canvas.SetCount(_s.SnowFlakes);
                w.Show();
                _windows.Add(w);
            }
        }

        private void CloseWindows()
        {
            foreach (var w in _windows) w.Close();
            _windows.Clear();
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            // Монитор подключили/отключили или сменили разрешение — пересоздаём окна
            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (!_running) return;
                CloseWindows();
                CreateWindows();
            });
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastFrame;
            double minFrame = 1.0 / Math.Clamp(_s.SnowFps, 10, 144);
            if (dt < minFrame - 0.002) return; // ограничиваем FPS, чтобы не грузить систему
            _lastFrame = now;
            dt = Math.Min(dt, 0.1);

            foreach (var w in _windows)
                if (w.Visibility == Visibility.Visible)
                    w.Canvas.Step(dt, _s.SnowSpeed, _s.SnowWind);
        }

        private void CheckFullscreen()
        {
            foreach (var w in _windows)
            {
                bool hide = _s.SnowPauseOnFullscreen && Native.IsFullscreenAppOn(w.Monitor);
                if (hide && w.Visibility == Visibility.Visible)
                {
                    w.Visibility = Visibility.Hidden;
                }
                else if (!hide)
                {
                    if (w.Visibility != Visibility.Visible) w.Visibility = Visibility.Visible;
                    w.PlaceOnMonitor(); // держим снег поверх остальных окон
                }
            }
        }
    }
}
