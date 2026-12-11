using System;
using Microsoft.Win32;

namespace WinDecor.Core
{
    /// <summary>Автозапуск через HKCU\...\Run (права администратора не нужны).</summary>
    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "WinDecor";

        public static bool IsEnabled
        {
            get
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                    return key?.GetValue(ValueName) is string;
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void Set(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                if (enabled)
                    key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
                else
                    key.DeleteValue(ValueName, false);
            }
            catch
            {
                // Нет доступа к реестру — просто ничего не делаем
            }
        }
    }
}
