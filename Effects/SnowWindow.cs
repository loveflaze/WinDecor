using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WinDecor.Core;

namespace WinDecor.Effects
{
    /// <summary>
    /// Прозрачное окно поверх всего экрана одного монитора.
    /// Клики мыши проходят сквозь него, в Alt+Tab и на панели задач его нет.
    /// </summary>
    internal sealed class SnowWindow : Window
    {
        private readonly System.Drawing.Rectangle _bounds; // в физических пикселях

        public SnowCanvas Canvas { get; } = new SnowCanvas();
        public IntPtr Hwnd { get; private set; }
        public IntPtr Monitor { get; private set; }

        public SnowWindow(System.Drawing.Rectangle bounds)
        {
            _bounds = bounds;

            Title = "WinDecor Snow";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Focusable = false;
            IsHitTestVisible = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = bounds.X;
            Top = bounds.Y;
            Width = bounds.Width;
            Height = bounds.Height;
            Content = Canvas;

            SourceInitialized += (_, _) =>
            {
                Hwnd = new WindowInteropHelper(this).Handle;
                Native.AddExStyle(Hwnd, Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED |
                                        Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
                PlaceOnMonitor();
            };
            Loaded += (_, _) => PlaceOnMonitor();
        }

        /// <summary>Точно растянуть окно на свой монитор (в пикселях, с учётом масштабирования).</summary>
        public void PlaceOnMonitor()
        {
            if (Hwnd == IntPtr.Zero) return;
            Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height,
                Native.SWP_NOACTIVATE);
            Monitor = Native.MonitorFromWindow(Hwnd, Native.MONITOR_DEFAULTTONEAREST);
        }
    }
}
