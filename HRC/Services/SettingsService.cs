using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HRC.Services;

public class AppSettings
{
    public string SdrUrl { get; set; } = "localhost:4532";
    public string SdrConfigDir { get; set; } = "";
    public string Theme { get; set; } = "Dark";
    public string Callsign { get; set; } = "";
    public string DateTimeFormat { get; set; } = "yyyy-MM-dd HH:mm";
    public string TimeZoneId { get; set; } = "UTC";
}

public static class SettingsService
{
    private static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HRC", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(Path)) return new AppSettings();
            var json = File.ReadAllText(Path);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch { return new AppSettings(); }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path, json);
        }
        catch { }
    }
}
