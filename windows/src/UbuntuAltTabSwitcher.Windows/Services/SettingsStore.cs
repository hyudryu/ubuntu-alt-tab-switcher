using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using UbuntuAltTabSwitcher.Core;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _path;

    internal SettingsStore()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "UbuntuAltTabSwitcher");
        _path = Path.Combine(directory, "settings.json");
    }

    internal AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path))
                return Normalize(new AppSettings());
            var json = File.ReadAllText(_path);
            return Normalize(JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings());
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            return Normalize(new AppSettings());
        }
    }

    internal void Save(AppSettings settings)
    {
        var normalized = Normalize(settings);
        var directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(normalized, JsonOptions));
        File.Move(temporaryPath, _path, overwrite: true);
    }

    internal void ResetBindings()
    {
        var settings = Load();
        settings.Bindings = SlotResolver.NormalizeBindings(
            Array.Empty<SlotDescriptor?>()).ToList();
        Save(settings);
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        settings.Bindings = SlotResolver.NormalizeBindings(settings.Bindings).ToList();
        return settings;
    }
}
