using System.Windows;
using System.Windows.Interop;
using NocturnusScaena.Native;
using NocturnusScaena.Services;

namespace NocturnusScaena.Windows;

public partial class WallpaperWindow : Window
{
    private readonly PauseService _pause;
    private MonitorInfo _monitor;
    private bool _attached;

    public WallpaperWindow(MonitorInfo monitor, PauseService pause)
    {
        _monitor = monitor;
        _pause = pause;

        // The BlazorWebView reads its services from this resource.
        Resources.Add("services", App.Services);

        InitializeComponent();

        // A wallpaper must never grab focus when it appears.
        ShowActivated = false;

        // Tell the Blazor page which monitor it is drawing for, so it can freeze its own animations.
        Web.RootComponents[0].Parameters = new Dictionary<string, object?>
        {
            ["MonitorId"] = monitor.DeviceName
        };

        // Once the web view is ready, move the window behind the desktop icons.
        Web.BlazorWebViewInitialized += (_, _) =>
        {
            DesktopHost.AttachToDesktop(Handle, _monitor);
            _attached = true;
            ApplyPause();
        };

        _pause.Changed += ApplyPause;
        Closed += (_, _) => _pause.Changed -= ApplyPause;
    }

    private IntPtr Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Called by MonitorService when this monitor moved or changed resolution.</summary>
    public void MoveTo(MonitorInfo monitor)
    {
        _monitor = monitor;
        if (_attached) DesktopHost.Place(Handle, monitor);
    }

    // Hiding the web view tells Chromium the page is not visible, so it stops rendering
    // frames entirely. That is what frees the GPU while a game is fullscreen on this monitor.
    private void ApplyPause()
    {
        Web.Visibility = _pause.IsFullscreen(_monitor.DeviceName)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    //Diagnostics
    /*
    // TEMPORARY: write the diagnostics report 8 seconds after start.
    Loaded += async (_, _) =>
    {
        await Task.Delay(8000);
        DesktopDiagnostics.WriteReport(new WindowInteropHelper(this).Handle);
    };
    */
}
