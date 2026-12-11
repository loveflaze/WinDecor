using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WinDecor.Core;

namespace WinDecor.Widgets
{
    /// <summary>Загрузка процессора, памяти и диска C:.</summary>
    internal sealed class SystemWidget : WidgetWindow
    {
        private const double BarWidth = 210;

        private sealed class Meter
        {
            public TextBlock Value = null!;
            public Border Fill = null!;
        }

        private readonly Meter _cpu, _ram, _disk;
        private long _prevIdle, _prevKernel, _prevUser;
        private int _tickCount;

        public SystemWidget() : base("system", "Система")
        {
            var root = new StackPanel();
            var title = Text("Система", 13, FontWeights.SemiBold, 0.7);
            title.Margin = new Thickness(0, 0, 0, 8);
            root.Children.Add(title);

            _cpu = AddMeter(root, "Процессор", Color.FromRgb(0x4C, 0xC2, 0xFF));
            _ram = AddMeter(root, "Память", Color.FromRgb(0xB4, 0x7C, 0xFF));
            _disk = AddMeter(root, "Диск C:", Color.FromRgb(0x4C, 0xD9, 0x7B));
            Card.Child = root;

            Native.GetSystemTimes(out _prevIdle, out _prevKernel, out _prevUser);
            Tick();
        }

        private static Meter AddMeter(Panel parent, string label, Color color)
        {
            var m = new Meter();
            var header = new Grid { Width = BarWidth, Margin = new Thickness(0, 6, 0, 4) };
            header.Children.Add(Text(label, 13, FontWeights.Normal, 0.85));
            m.Value = Text("—", 13, FontWeights.SemiBold);
            m.Value.HorizontalAlignment = HorizontalAlignment.Right;
            header.Children.Add(m.Value);

            var track = new Border
            {
                Width = BarWidth,
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255))
            };
            m.Fill = new Border
            {
                Width = 0,
                Height = 6,
                CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(color)
            };
            var bar = new Grid();
            bar.Children.Add(track);
            bar.Children.Add(m.Fill);

            parent.Children.Add(header);
            parent.Children.Add(bar);
            return m;
        }

        private static void Set(Meter m, double percent, string text)
        {
            percent = Math.Clamp(percent, 0, 100);
            m.Fill.Width = BarWidth * percent / 100.0;
            m.Value.Text = text;
        }

        public override void Tick()
        {
            // Процессор
            if (Native.GetSystemTimes(out long idle, out long kernel, out long user))
            {
                long dIdle = idle - _prevIdle, dKernel = kernel - _prevKernel, dUser = user - _prevUser;
                long total = dKernel + dUser; // kernel уже включает idle
                if (total > 0)
                {
                    double cpu = 100.0 * (total - dIdle) / total;
                    Set(_cpu, cpu, $"{cpu:0}%");
                }
                _prevIdle = idle; _prevKernel = kernel; _prevUser = user;
            }

            // Память
            var (load, used, totalGb) = Native.GetMemory();
            Set(_ram, load, $"{used:0.0} / {totalGb:0.0} ГБ");

            // Диск — раз в 10 секунд достаточно
            if (_tickCount++ % 10 == 0)
            {
                try
                {
                    var d = new DriveInfo("C");
                    double totalD = d.TotalSize / 1073741824.0;
                    double freeD = d.AvailableFreeSpace / 1073741824.0;
                    Set(_disk, 100.0 * (totalD - freeD) / totalD, $"свободно {freeD:0} ГБ");
                }
                catch
                {
                    Set(_disk, 0, "—");
                }
            }
        }
    }
}
