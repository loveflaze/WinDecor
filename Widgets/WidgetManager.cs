using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using WinDecor.Core;

namespace WinDecor.Widgets
{
    /// <summary>Создаёт, показывает и прячет виджеты.</summary>
    internal sealed class WidgetManager
    {
        /// <summary>Все доступные виджеты: ключ → (название, конструктор).</summary>
        public static readonly (string Key, string Name, Func<WidgetWindow> Create)[] Available =
        {
            ("clock", "Часы и дата", () => new ClockWidget()),
            ("system", "Процессор, память, диск", () => new SystemWidget()),
            ("notes", "Заметки", () => new NotesWidget()),
        };

        private readonly Dictionary<string, WidgetWindow> _open = new();
        private readonly DispatcherTimer _timer;

        public event Action? Changed;

        public WidgetManager()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) =>
            {
                foreach (var w in _open.Values) w.Tick();
            };
            _timer.Start();
        }

        public void Apply(AppSettings s)
        {
            int index = 0;
            foreach (var (key, _, create) in Available)
            {
                var st = s.GetWidget(key);
                bool isOpen = _open.TryGetValue(key, out var win);

                if (st.Enabled && !isOpen)
                {
                    win = create();
                    PlaceWindow(win, st, index);
                    win.ApplyStyle(s);
                    win.Show();
                    _open[key] = win;
                }
                else if (!st.Enabled && isOpen)
                {
                    win!.Close();
                    _open.Remove(key);
                }
                else if (isOpen)
                {
                    win!.ApplyStyle(s);
                }
                index++;
            }
        }

        public void SetEnabled(string key, bool enabled)
        {
            App.Settings.GetWidget(key).Enabled = enabled;
            App.Settings.Save();
            Apply(App.Settings);
            Changed?.Invoke();
        }

        public void ResetPositions()
        {
            int index = 0;
            foreach (var (key, _, _) in Available)
            {
                var st = App.Settings.GetWidget(key);
                st.Left = null;
                st.Top = null;
                if (_open.TryGetValue(key, out var win))
                    PlaceWindow(win, st, index);
                index++;
            }
            App.Settings.Save();
        }

        private static void PlaceWindow(Window win, WidgetState st, int index)
        {
            var area = SystemParameters.WorkArea; // основной монитор без панели задач
            double defLeft = area.Right - 300;
            double defTop = area.Top + 20 + index * 175;

            double left = st.Left ?? defLeft;
            double top = st.Top ?? defTop;

            // Если виджет оказался за пределами экранов (например, отключили монитор) — возвращаем
            double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
            double vr = vl + SystemParameters.VirtualScreenWidth, vb = vt + SystemParameters.VirtualScreenHeight;
            if (left < vl - 50 || left > vr - 80 || top < vt - 20 || top > vb - 60)
            {
                left = defLeft;
                top = defTop;
            }

            win.Left = left;
            win.Top = top;
        }
    }
}
