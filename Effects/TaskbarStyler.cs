using System;
using System.Windows.Media;
using System.Windows.Threading;
using WinDecor.Core;

namespace WinDecor.Effects
{
    /// <summary>
    /// Прозрачность / цвет / размытие панели задач.
    /// Проводник постоянно перерисовывает панель, поэтому эффект переприменяется по таймеру.
    /// </summary>
    internal sealed class TaskbarStyler
    {
        private const int ACCENT_DISABLED = 0;
        private const int ACCENT_ENABLE_TRANSPARENTGRADIENT = 2;
        private const int ACCENT_ENABLE_BLURBEHIND = 3;
        private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

        private readonly DispatcherTimer _timer;
        private TaskbarMode _mode = TaskbarMode.Normal;
        private uint _abgr;
        private bool _applied;

        public TaskbarStyler()
        {
            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
            _timer.Tick += (_, _) => ApplyNow();
        }

        public void Apply(AppSettings s)
        {
            _mode = s.TaskbarMode;
            _abgr = AppSettings.TryParseColor(s.TaskbarColor, out Color c) ? ToAbgr(c) : 0x66301810u;

            if (_mode == TaskbarMode.Normal)
            {
                _timer.Stop();
                if (_applied) Restore();
            }
            else
            {
                ApplyNow();
                _timer.Start();
            }
        }

        private void ApplyNow()
        {
            (int state, uint color) = _mode switch
            {
                TaskbarMode.Clear => (ACCENT_ENABLE_TRANSPARENTGRADIENT, 0u),
                TaskbarMode.Tinted => (ACCENT_ENABLE_TRANSPARENTGRADIENT, _abgr),
                TaskbarMode.Blur => (ACCENT_ENABLE_BLURBEHIND, _abgr),
                // У акрила нулевая прозрачность даёт артефакты — подстрахуемся
                TaskbarMode.Acrylic => (ACCENT_ENABLE_ACRYLICBLURBEHIND, (_abgr & 0xFF000000) == 0 ? _abgr | 0x01000000 : _abgr),
                _ => (ACCENT_DISABLED, 0u)
            };

            foreach (var hwnd in Native.FindTaskbars())
                Native.SetAccent(hwnd, state, 2, color);
            _applied = true;
        }

        public void Restore()
        {
            _timer.Stop();
            foreach (var hwnd in Native.FindTaskbars())
                Native.SetAccent(hwnd, ACCENT_DISABLED, 0, 0);
            _applied = false;
        }

        private static uint ToAbgr(Color c) =>
            ((uint)c.A << 24) | ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;
    }
}
