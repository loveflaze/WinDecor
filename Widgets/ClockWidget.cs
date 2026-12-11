using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace WinDecor.Widgets
{
    internal sealed class ClockWidget : WidgetWindow
    {
        private static readonly CultureInfo Ru = new CultureInfo("ru-RU");

        private readonly TextBlock _time;
        private readonly TextBlock _seconds;
        private readonly TextBlock _date;

        public ClockWidget() : base("clock", "Часы")
        {
            _time = Text("00:00", 52, FontWeights.Light);
            _seconds = Text("00", 20, FontWeights.Normal, 0.6);
            _seconds.Margin = new Thickness(6, 0, 0, 10);
            _seconds.VerticalAlignment = VerticalAlignment.Bottom;
            _date = Text("", 15, FontWeights.Normal, 0.75);
            _date.Margin = new Thickness(2, -4, 0, 0);

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(_time);
            row.Children.Add(_seconds);

            var root = new StackPanel { MinWidth = 200 };
            root.Children.Add(row);
            root.Children.Add(_date);
            Card.Child = root;

            Tick();
        }

        public override void Tick()
        {
            var now = DateTime.Now;
            _time.Text = now.ToString("HH:mm");
            _seconds.Text = now.ToString("ss");
            string date = now.ToString("dddd, d MMMM", Ru);
            _date.Text = char.ToUpper(date[0], Ru) + date.Substring(1);
        }
    }
}
