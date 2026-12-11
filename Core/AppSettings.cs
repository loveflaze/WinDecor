using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;
using System.Windows.Threading;

namespace WinDecor.Core
{
    public enum TaskbarMode
    {
        Normal,
        Clear,
        Tinted,
        Blur,
        Acrylic
    }

    public class WidgetState
    {
        public bool Enabled { get; set; }
        public double? Left { get; set; }
        public double? Top { get; set; }
    }

    public class AppSettings
    {
        // ---- Снег ----
        public bool SnowEnabled { get; set; } = true;
        public bool SnowOnlyInWinter { get; set; } = true;
        public bool SnowPauseOnFullscreen { get; set; } = true;
        public int SnowFlakes { get; set; } = 140;
        public double SnowSpeed { get; set; } = 1.0;
        public double SnowWind { get; set; } = 10;
        public int SnowFps { get; set; } = 40;

        // ---- Панель задач ----
        public TaskbarMode TaskbarMode { get; set; } = TaskbarMode.Normal;
        public string TaskbarColor { get; set; } = "#66101830";

        // ---- Виджеты ----
        public bool WidgetsOnTop { get; set; } = false;
        public double WidgetOpacity { get; set; } = 0.8;
        public string NotesText { get; set; } = "";
        public Dictionary<string, WidgetState> Widgets { get; set; } = new()
        {
            ["clock"] = new WidgetState { Enabled = true },
            ["system"] = new WidgetState { Enabled = true },
            ["notes"] = new WidgetState { Enabled = false },
        };

        public WidgetState GetWidget(string key)
        {
            if (!Widgets.TryGetValue(key, out var st))
            {
                st = new WidgetState();
                Widgets[key] = st;
            }
            return st;
        }

        // ---- Хранение ----
        public static string Folder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinDecor");

        private static string FilePath => Path.Combine(Folder, "settings.json");

        public static bool Exists => File.Exists(FilePath);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
                }
            }
            catch
            {
                // Повреждённый файл — начинаем с настроек по умолчанию
            }
            return new AppSettings();
        }

        private DispatcherTimer? _saveTimer;

        /// <summary>Сохранить с задержкой (чтобы не писать файл на каждое движение ползунка).</summary>
        public void Save()
        {
            if (_saveTimer == null)
            {
                _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                _saveTimer.Tick += (_, _) => { _saveTimer!.Stop(); SaveNow(); };
            }
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        public void SaveNow()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
            }
            catch
            {
                // Не критично
            }
        }

        public static bool TryParseColor(string? text, out Color color)
        {
            color = Colors.Transparent;
            if (string.IsNullOrWhiteSpace(text)) return false;
            try
            {
                var obj = ColorConverter.ConvertFromString(text.Trim());
                if (obj is Color c)
                {
                    color = c;
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}
