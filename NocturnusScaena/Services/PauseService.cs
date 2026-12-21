using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using NocturnusScaena.Native;

namespace NocturnusScaena.Services;

/// <summary>
/// Decides when the wallpaper should stop drawing.
///   Fullscreen: a game or video covers a monitor. That monitor's wallpaper window is hidden,
///               so its web view stops rendering and the GPU is free for the game.
///   Manual:     the tray "Pause wallpaper" switch. The picture freezes but stays visible.
/// </summary>
public sealed class PauseService : IDisposable
{
    private const int GWL_STYLE = -16;
    private const long WS_CAPTION = 0x00C00000L;
    private const int DWMWA_CLOAKED = 14;

    // Windows that cover a whole monitor but are part of the desktop itself.
    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.Ordinal)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "MultitaskingViewFrame",
        "XamlExplorerHostIslandWindow",
        "Windows.UI.Core.CoreWindow",
    };

    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;

    private HashSet<string> _fullscreen = new();
    private bool _manual;
    private bool _lastEnabled;
    private bool _disposed;

    /// <summary>Raised on the UI thread whenever the pause state of any monitor changes.</summary>
    public event Action? Changed;

    public PauseService(SettingsService settings)
    {
        _settings = settings;
        _lastEnabled = settings.Current.PauseOnFullscreen;

        // One cheap check per second: foreground window, its size, its monitor.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Poll();

        _settings.Changed += OnSettingsChanged;
    }

    public void Start()
    {
        _timer.Start();
        Poll();
    }

    /// <summary>Tray switch. Freezes the picture on every monitor.</summary>
    public bool ManualPause
    {
        get => _manual;
        set
        {
            if (_manual == value) return;
            _manual = value;
            Changed?.Invoke();
        }
    }

    /// <summary>True when a fullscreen app covers this monitor. The window should be hidden.</summary>
    public bool IsFullscreen(string monitorName) => _fullscreen.Contains(monitorName);

    /// <summary>True when animations on this monitor should stand still.</summary>
    public bool IsFrozen(string monitorName) => _manual || IsFullscreen(monitorName);

    private void OnSettingsChanged()
    {
        // The brightness slider raises Changed many times a second; only react to our own switch.
        if (_settings.Current.PauseOnFullscreen == _lastEnabled) return;
        _lastEnabled = _settings.Current.PauseOnFullscreen;
        Poll();
    }

    private void Poll()
    {
        var next = _settings.Current.PauseOnFullscreen
            ? DetectFullscreenMonitors()
            : new HashSet<string>();

        if (next.SetEquals(_fullscreen)) return;

        _fullscreen = next;
        Changed?.Invoke();
    }

    private static HashSet<string> DetectFullscreenMonitors()
    {
        var result = new HashSet<string>();

        var window = GetForegroundWindow();
        if (window == IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window) || IsCloaked(window))
            return result;

        if (IgnoredClasses.Contains(ClassOf(window))) return result;

        // Our own Settings window is never a reason to pause.
        GetWindowThreadProcessId(window, out var processId);
        if (processId == (uint)Environment.ProcessId) return result;

        // A normal maximized window has a title bar. Games, video players and
        // browser fullscreen do not, so this keeps maximized windows from counting.
        long style = GetWindowLongPtr(window, GWL_STYLE).ToInt64();
        if ((style & WS_CAPTION) == WS_CAPTION) return result;

        if (!GetWindowRect(window, out var rect)) return result;

        var monitor = Displays.FromWindow(window);
        if (monitor is null) return result;
        var m = monitor.Value;

        bool coversMonitor =
            rect.Left <= m.X && rect.Top <= m.Y &&
            rect.Right >= m.X + m.Width && rect.Bottom >= m.Y + m.Height;

        if (coversMonitor) result.Add(m.DeviceName);
        return result;
    }

    private static string ClassOf(IntPtr window)
    {
        var text = new StringBuilder(256);
        GetClassName(window, text, text.Capacity);
        return text.ToString();
    }

    private static bool IsCloaked(IntPtr window)
    {
        return DwmGetWindowAttribute(window, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        _settings.Changed -= OnSettingsChanged;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out RECT rect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
}
