using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using NocturnusScaena.Native;
using NocturnusScaena.Windows;

namespace NocturnusScaena.Services;

/// <summary>
/// Keeps exactly one wallpaper window on every connected monitor. When a monitor is
/// plugged in, unplugged, moved or changes resolution, the windows follow.
/// </summary>
public sealed class MonitorService : IDisposable
{
    private readonly PauseService _pause;
    private readonly Dictionary<string, WallpaperWindow> _windows = new();
    private readonly DispatcherTimer _settle;
    private bool _started;
    private bool _disposed;

    public MonitorService(PauseService pause)
    {
        _pause = pause;

        // Windows raises the display-change event several times in a row.
        // Wait until things go quiet before touching any window.
        _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _settle.Tick += (_, _) =>
        {
            _settle.Stop();
            Sync();
        };
    }

    public void Start()
    {
        if (_started) return;
        _started = true;

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Sync();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // This event arrives on a background thread.
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            _settle.Stop();
            _settle.Start();
        });
    }

    private void Sync()
    {
        if (_disposed) return;

        var monitors = Displays.GetAll();
        var present = new HashSet<string>();

        foreach (var monitor in monitors)
        {
            present.Add(monitor.DeviceName);

            if (_windows.TryGetValue(monitor.DeviceName, out var existing))
            {
                existing.MoveTo(monitor);
                continue;
            }

            var window = new WallpaperWindow(monitor, _pause);
            _windows[monitor.DeviceName] = window;
            window.Show();
        }

        foreach (var name in _windows.Keys.Where(n => !present.Contains(n)).ToList())
        {
            CloseQuietly(_windows[name]);
            _windows.Remove(name);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _settle.Stop();

        foreach (var window in _windows.Values) CloseQuietly(window);
        _windows.Clear();
    }

    private static void CloseQuietly(Window window)
    {
        try
        {
            window.Close();
        }
        catch (InvalidOperationException)
        {
            // Already closing because the app is shutting down.
        }
    }
}
