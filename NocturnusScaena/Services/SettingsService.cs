using System.IO;
using System.Text.Json;

namespace NocturnusScaena.Services;

public class AppSettings
{
    public bool AnimationsEnabled { get; set; } = true;
    public bool NeonFlicker { get; set; } = true;
    public int Brightness { get; set; } = 100; // percent, 30 to 100
    public bool PauseOnFullscreen { get; set; } = true;
    public bool CloudsEnabled { get; set; } = true;
    public bool FogEnabled { get; set; } = true;
    public int FogDensity { get; set; } = 70; // percent, 10 to 100
    public bool StartWithWindows { get; set; } = false;
}

/// <summary>
/// Holds the app settings, saves them to %AppData%\NocturnusScaena\settings.json,
/// and raises Changed so open windows update live.
/// </summary>
public class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;

    public AppSettings Current { get; private set; }

    public event Action? Changed;

    public SettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NocturnusScaena");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "settings.json");
        Current = Load();
    }

    public void Update(Action<AppSettings> change, bool save = true)
    {
        change(Current);
        Current.Brightness = Math.Clamp(Current.Brightness, 30, 100);
        Current.FogDensity = Math.Clamp(Current.FogDensity, 10, 100);

        if (save) Save();
        Changed?.Invoke();
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath)) ?? new AppSettings();
            }
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new AppSettings();
    }

    private void Save()
    {
        try
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch
        {
            // Failing to save should never crash the wallpaper.
        }
    }
}
