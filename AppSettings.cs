using System;
using System.IO;
using System.Text.Json;

namespace RandomVideoPopup
{
    public class AppSettings
    {
        public string VideoPath { get; set; } = string.Empty;
        public double MinInterval { get; set; } = 10;
        public double MaxInterval { get; set; } = 30;
        public string IntervalUnit { get; set; } = "Seconds"; // "Seconds" or "Minutes"
        public double Volume { get; set; } = 0.5; // 0.0 to 1.0
        public double VideoSizePercent { get; set; } = 50; // 10% to 100% of screen size
        public string PositionMode { get; set; } = "Center"; // "Center", "Random", "TopLeft", "TopRight", "BottomLeft", "BottomRight"
        public bool MinimizeToTray { get; set; } = true;

        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RandomVideoPopup",
            "settings.json"
        );

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load settings: {ex.Message}");
            }

            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                string? directory = Path.GetDirectoryName(SettingsFilePath);
                if (directory != null && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.ReadAllText(SettingsFilePath); // Dummy check (actually we just write)
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }
    }
}
