using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WinDecor.Core;
using WinDecor.Widgets;

namespace WinDecor.UI
{
    /// <summary>Окно настроек. Все изменения применяются сразу.</summary>
    internal sealed class SettingsWindow : Window
    {
        private static readonly Brush Muted = new SolidColorBrush(Color.FromArgb(0xA0, 255, 255, 255));
        private static readonly Brush CardBg = new SolidColorBrush(Color.FromArgb(0x10, 255, 255, 255));

        private readonly App _app;
        private readonly AppSettings _s;
        private StackPanel _section = null!;
        private readonly System.Collections.Generic.Dictionary<string, CheckBox> _widgetBoxes = new();

        public SettingsWindow(App app)
        {
            _app = app;
            _s = App.Settings;

            Title = "WinDecor — настройки";
            Width = 500;
            Height = 760;
            MinWidth = 420;
            MinHeight = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x1F, 0x23));
            Foreground = Brushes.White;
            FontFamily = WidgetWindow.TextFont;
            FontSize = 14;

            var root = new StackPanel { Margin = new Thickness(24, 20, 24, 28) };

            var header = new TextBlock
            {
                Text = "WinDecor",
                FontSize = 28,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WidgetWindow.UiFont
            };
            root.Children.Add(header);
            root.Children.Add(new TextBlock
            {
                Text = "Снег, виджеты и панель задач. Изменения применяются сразу.",
                Foreground = Muted,
                Margin = new Thickness(0, 2, 0, 8),
                TextWrapping = TextWrapping.Wrap
            });

            // ---------- Снег ----------
            Section(root, "❄  Снег");
            Check("Показывать снег", _s.SnowEnabled, v => _s.SnowEnabled = v);
            Check("Только зимой (декабрь — февраль)", _s.SnowOnlyInWinter, v => _s.SnowOnlyInWinter = v);
            Check("Прятать снег в полноэкранных играх и видео", _s.SnowPauseOnFullscreen, v => _s.SnowPauseOnFullscreen = v);
            SliderRow("Количество снежинок", 20, 500, _s.SnowFlakes, 10, v => _s.SnowFlakes = (int)v, v => $"{v:0}");
            SliderRow("Скорость падения", 0.2, 3, _s.SnowSpeed, 0.1, v => _s.SnowSpeed = v, v => $"{v:0.0}×");
            SliderRow("Ветер (← влево / вправо →)", -80, 80, _s.SnowWind, 5, v => _s.SnowWind = v, v => $"{v:0}");
            SliderRow("Плавность (кадров в секунду)", 20, 60, _s.SnowFps, 5, v => _s.SnowFps = (int)v, v => $"{v:0}");

            // ---------- Панель задач ----------
            Section(root, "▭  Панель задач");
            var modes = new (TaskbarMode Mode, string Name)[]
            {
                (TaskbarMode.Normal, "Стандартная (как в Windows)"),
                (TaskbarMode.Clear, "Полностью прозрачная"),
                (TaskbarMode.Tinted, "Прозрачная с оттенком цвета"),
                (TaskbarMode.Blur, "Размытие"),
                (TaskbarMode.Acrylic, "Акрил (размытие + цвет)"),
            };
            var combo = new ComboBox { Margin = new Thickness(0, 4, 0, 8), HorizontalAlignment = HorizontalAlignment.Stretch };
            foreach (var m in modes)
            {
                combo.Items.Add(new ComboBoxItem { Content = m.Name, Tag = m.Mode });
                if (m.Mode == _s.TaskbarMode) combo.SelectedIndex = combo.Items.Count - 1;
            }
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedItem is ComboBoxItem item && item.Tag is TaskbarMode mode)
                {
                    _s.TaskbarMode = mode;
                    Changed();
                }
            };
            _section.Children.Add(combo);

            _section.Children.Add(Label("Цвет оттенка (#AARRGGBB, AA — непрозрачность):"));
            var colorRow = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var swatch = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(10, 0, 0, 0),
                BorderThickness = new Thickness(1),
                BorderBrush = Muted
            };
            DockPanel.SetDock(swatch, Dock.Right);
            var colorBox = new TextBox { Text = _s.TaskbarColor, VerticalContentAlignment = VerticalAlignment.Center };
            void UpdateSwatch()
            {
                if (AppSettings.TryParseColor(colorBox.Text, out Color c))
                {
                    swatch.Background = new SolidColorBrush(c);
                    _s.TaskbarColor = colorBox.Text.Trim();
                    Changed();
                }
            }
            colorBox.TextChanged += (_, _) => UpdateSwatch();
            colorRow.Children.Add(swatch);
            colorRow.Children.Add(colorBox);
            _section.Children.Add(colorRow);
            if (AppSettings.TryParseColor(_s.TaskbarColor, out Color initial))
                swatch.Background = new SolidColorBrush(initial);

            var presets = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
            foreach (var (name, value) in new[]
                     {
                         ("Ночь", "#88101830"), ("Лёд", "#5590C8FF"), ("Хвоя", "#66164030"),
                         ("Вино", "#66501020"), ("Чёрный", "#AA000000")
                     })
            {
                var b = new Button { Content = name, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 4, 10, 4) };
                b.Click += (_, _) => colorBox.Text = value;
                presets.Children.Add(b);
            }
            _section.Children.Add(presets);
            _section.Children.Add(Hint("Экспериментально: в некоторых сборках Windows 11 эффект может " +
                                       "не проявиться или мерцать. Расскажи, как это выглядит у тебя, и я доработаю."));

            // ---------- Виджеты ----------
            Section(root, "▦  Виджеты");
            foreach (var (key, name, _) in WidgetManager.Available)
            {
                string k = key;
                var cb = Check(name, _s.GetWidget(k).Enabled, null);
                cb.Checked += (_, _) => _app.Widgets.SetEnabled(k, true);
                cb.Unchecked += (_, _) => _app.Widgets.SetEnabled(k, false);
                _widgetBoxes[k] = cb;
            }
            Check("Поверх всех окон", _s.WidgetsOnTop, v => _s.WidgetsOnTop = v);
            SliderRow("Непрозрачность фона", 0.1, 1.0, _s.WidgetOpacity, 0.05, v => _s.WidgetOpacity = v, v => $"{v * 100:0}%");
            var reset = new Button { Content = "Вернуть виджеты на место", Margin = new Thickness(0, 8, 0, 4), HorizontalAlignment = HorizontalAlignment.Left };
            reset.Click += (_, _) => _app.Widgets.ResetPositions();
            _section.Children.Add(reset);
            _section.Children.Add(Hint("Перетаскивай виджеты мышью. Правый клик по виджету — меню."));

            // ---------- Система ----------
            Section(root, "⚙  Система");
            var auto = Check("Запускать вместе с Windows", Autostart.IsEnabled, null);
            auto.Checked += (_, _) => Autostart.Set(true);
            auto.Unchecked += (_, _) => Autostart.Set(false);
            _section.Children.Add(Hint("Приложение живёт в трее (значок снежинки возле часов). " +
                                       "Закрытие этого окна не выключает его — для выхода используй меню значка."));

            Content = new ScrollViewer
            {
                Content = root,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            // Если виджет скрыли через его меню — обновим галочку
            _app.Widgets.Changed += SyncWidgetBoxes;
            Closed += (_, _) => _app.Widgets.Changed -= SyncWidgetBoxes;
        }

        private void SyncWidgetBoxes()
        {
            foreach (var (key, cb) in _widgetBoxes)
            {
                bool enabled = _s.GetWidget(key).Enabled;
                if (cb.IsChecked != enabled) cb.IsChecked = enabled;
            }
        }

        private void Changed()
        {
            _s.Save();
            _app.ApplyAll();
        }

        // ---------- Построители разметки ----------

        private void Section(Panel root, string title)
        {
            root.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WidgetWindow.UiFont,
                Margin = new Thickness(0, 18, 0, 8)
            });
            _section = new StackPanel();
            root.Children.Add(new Border
            {
                Background = CardBg,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 10, 16, 12),
                Child = _section
            });
        }

        private CheckBox Check(string text, bool value, Action<bool>? onChange)
        {
            var cb = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
            if (onChange != null)
            {
                cb.Checked += (_, _) => { onChange(true); Changed(); };
                cb.Unchecked += (_, _) => { onChange(false); Changed(); };
            }
            _section.Children.Add(cb);
            return cb;
        }

        private void SliderRow(string text, double min, double max, double value, double step,
                               Action<double> onChange, Func<double, string> format)
        {
            var head = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            head.Children.Add(Label(text));
            var val = new TextBlock { Text = format(value), HorizontalAlignment = HorizontalAlignment.Right, Foreground = Muted };
            head.Children.Add(val);
            _section.Children.Add(head);

            var slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Clamp(value, min, max),
                TickFrequency = step,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 2, 0, 0)
            };
            slider.ValueChanged += (_, e) =>
            {
                val.Text = format(e.NewValue);
                onChange(e.NewValue);
                Changed();
            };
            _section.Children.Add(slider);
        }

        private static TextBlock Label(string text) =>
            new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

        private static TextBlock Hint(string text) =>
            new TextBlock
            {
                Text = text,
                Foreground = Muted,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 2)
            };
    }
}
