using Microsoft.Win32;

namespace NocturnusScaena.Services;

/// <summary>
/// Adds or removes the "start with Windows" entry for the current user.
/// It only touches HKCU, so no admin rights are needed.
/// </summary>
public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NocturnusScaena";

    /// <summary>The flag lets the app wait for the desktop to exist when it starts at sign-in.</summary>
    public const string AutostartFlag = "--autostart";

    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return;

            if (enabled && Environment.ProcessPath is { } exe)
                key.SetValue(ValueName, $"\"{exe}\" {AutostartFlag}");
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        catch
        {
            // Start with Windows is a convenience. It must never crash the wallpaper.
        }
    }
}
