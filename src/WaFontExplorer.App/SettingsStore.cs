using System;
using System.IO;
using System.Text.Json;

namespace WaFontExplorer.App;

/// <summary>
/// JSON-backed settings load/save. Stored under the per-user roaming
/// AppData folder so it follows the user across machines on a domain.
/// Failures are intentionally swallowed; we never want a corrupt or
/// unreadable settings file to prevent the app from launching.
/// </summary>
public static class SettingsStore
{
    private const string AppFolderName = "WaFontExplorer";
    private const string FileName = "settings.json";

    private static readonly JsonSerializerOptions s_options = new()
    {
        WriteIndented = true,
    };

    public static string SettingsPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                AppFolderName);
            return Path.Combine(dir, FileName);
        }
    }

    public static AppSettings LoadOrDefault()
    {
        try
        {
            var path = SettingsPath;
            if (!File.Exists(path)) return new AppSettings();

            using var stream = File.OpenRead(path);
            var loaded = JsonSerializer.Deserialize<AppSettings>(stream, s_options);
            return loaded ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var path = SettingsPath;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            // Write to a temp file then move, so a crash mid-write doesn't
            // truncate the existing settings.
            var tmp = path + ".tmp";
            using (var stream = File.Create(tmp))
            {
                JsonSerializer.Serialize(stream, settings, s_options);
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        catch
        {
            // Best-effort: persistence failure should not crash the app on close.
        }
    }
}
