using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinDecor.Core
{
    /// <summary>Значок в области уведомлений (возле часов).</summary>
    internal sealed class TrayIcon : IDisposable
    {
        private readonly NotifyIcon _icon;
        private readonly ToolStripMenuItem _snowItem;

        public TrayIcon(App app)
        {
            _icon = new NotifyIcon
            {
                Text = "WinDecor",
                Icon = LoadIcon(),
                Visible = true
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Настройки", null, (_, _) => app.ShowSettings());

            _snowItem = new ToolStripMenuItem("Снег");
            _snowItem.Click += (_, _) =>
            {
                App.Settings.SnowEnabled = !App.Settings.SnowEnabled;
                App.Settings.Save();
                app.ApplyAll();
            };
            menu.Items.Add(_snowItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, (_, _) => app.Quit());

            menu.Opening += (_, _) => _snowItem.Checked = App.Settings.SnowEnabled;

            _icon.ContextMenuStrip = menu;
            _icon.DoubleClick += (_, _) => app.ShowSettings();
        }

        private static Icon LoadIcon()
        {
            try
            {
                var path = Environment.ProcessPath;
                if (path != null)
                {
                    var icon = Icon.ExtractAssociatedIcon(path);
                    if (icon != null) return icon;
                }
            }
            catch { }
            return SystemIcons.Application;
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
        }
    }
}
