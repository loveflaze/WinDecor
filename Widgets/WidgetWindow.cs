using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using WinDecor.Core;

namespace WinDecor.Widgets
{
    /// <summary>
    /// Основа для всех виджетов: окно без рамки со скруглённой «карточкой»,
    /// которое можно перетаскивать мышью. Позиция запоминается.
    /// </summary>
    internal abstract class WidgetWindow : Window
    {
        public static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily TextFont = new FontFamily("Segoe UI Variable Text, Segoe UI");

        public string Key { get; }
        protected Border Card { get; }
        private IntPtr _hwnd;
        private bool _ready;

        protected WidgetWindow(string key, string title)
        {
            Key = key;
            Title = title;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Foreground = Brushes.White;
            FontFamily = TextFont;

            Card = new Border
            {
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(18, 14, 18, 16),
                Margin = new Thickness(12),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)),
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Opacity = 0.35 }
            };
            Content = Card;

            MouseLeftButtonDown += (_, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { /* бывает при быстром клике */ }
                }
            };
            LocationChanged += (_, _) => SavePosition();

            var hideItem = new MenuItem { Header = "Скрыть виджет" };
            hideItem.Click += (_, _) => App.Instance.Widgets.SetEnabled(Key, false);
            var settingsItem = new MenuItem { Header = "Настройки WinDecor" };
            settingsItem.Click += (_, _) => App.Instance.ShowSettings();
            ContextMenu = new ContextMenu();
            ContextMenu.Items.Add(settingsItem);
            ContextMenu.Items.Add(hideItem);

            SourceInitialized += (_, _) =>
            {
                _hwnd = new WindowInteropHelper(this).Handle;
                Native.AddExStyle(_hwnd, Native.WS_EX_TOOLWINDOW); // не показывать в Alt+Tab
            };
            Loaded += (_, _) =>
            {
                _ready = true;
                if (!Topmost) Native.SendToBottom(_hwnd);
            };
            Deactivated += (_, _) =>
            {
                if (!Topmost) Native.SendToBottom(_hwnd);
            };
        }

        public void ApplyStyle(AppSettings s)
        {
            byte alpha = (byte)(Math.Clamp(s.WidgetOpacity, 0.05, 1.0) * 255);
            Card.Background = new SolidColorBrush(Color.FromArgb(alpha, 0x1C, 0x1E, 0x26));
            Topmost = s.WidgetsOnTop;
            if (!Topmost) Native.SendToBottom(_hwnd);
        }

        private void SavePosition()
        {
            if (!_ready) return;
            var st = App.Settings.GetWidget(Key);
            st.Left = Left;
            st.Top = Top;
            App.Settings.Save();
        }

        /// <summary>Вызывается раз в секунду.</summary>
        public virtual void Tick() { }

        // ---- Помощники для разметки ----

        protected static TextBlock Text(string text, double size, FontWeight weight, double opacity = 1.0) =>
            new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = weight,
                Opacity = opacity,
                Foreground = Brushes.White,
                FontFamily = UiFont
            };
    }
}
