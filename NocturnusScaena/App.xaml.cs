using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Extensions.DependencyInjection;
using NocturnusScaena.Native;
using NocturnusScaena.Services;
using NocturnusScaena.Windows;

namespace NocturnusScaena;

public partial class App : Application
{
    // Shared service container. Every Blazor view (wallpapers and settings) uses it,
    // so they all share the same SettingsService and PauseService instances.
    public static IServiceProvider Services { get; private set; } = null!;

    private PauseService? _pause;
    private MonitorService? _monitors;
    private SettingsWindow? _settingsWindow;
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Wallpaper windows come and go when monitors change. The app must only
        // end when the user picks Quit, never because the last window closed.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Started by Windows at sign-in: give Explorer up to 30 seconds to build the desktop.
        if (e.Args.Contains(StartupService.AutostartFlag))
            DesktopHost.WaitForShell(30_000);

        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<PauseService>();
        services.AddSingleton<MonitorService>();
        Services = services.BuildServiceProvider();

        // Keeps the start-with-Windows entry pointing at this exe, even if the app was moved.
        StartupService.Apply(Services.GetRequiredService<SettingsService>().Current.StartWithWindows);

        _pause = Services.GetRequiredService<PauseService>();
        _pause.Start();

        _monitors = Services.GetRequiredService<MonitorService>();
        _monitors.Start();

        CreateTrayIcon();
    }

    private void CreateTrayIcon()
    {
        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += (_, _) => ShowSettings();

        var pauseItem = new MenuItem { Header = "Pause wallpaper", IsCheckable = true };
        pauseItem.Checked += (_, _) => _pause!.ManualPause = true;
        pauseItem.Unchecked += (_, _) => _pause!.ManualPause = false;

        var quitItem = new MenuItem { Header = "Quit" };
        quitItem.Click += (_, _) => Shutdown();

        var menu = new ContextMenu();
        menu.Items.Add(settingsItem);
        menu.Items.Add(pauseItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(quitItem);

        // Ask for the size the tray really uses, so Windows picks the matching
        // hand-tuned picture from the .ico instead of shrinking a big one.
        int size = DesktopHost.SmallIconSize;
        using var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/NocturnusScaena.ico")).Stream;

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Nocturnus Scaena",
            Icon = new System.Drawing.Icon(iconStream, new System.Drawing.Size(size, size)),
            ContextMenu = menu
        };
        _trayIcon.TrayMouseDoubleClick += (_, _) => ShowSettings();
    }

    private void ShowSettings()
    {
        if (_settingsWindow is { IsLoaded: true })
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow();
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Close every wallpaper window first so the desktop never keeps a stray one.
        _monitors?.Dispose();
        _pause?.Dispose();
        _trayIcon?.Dispose();
        DesktopHost.RefreshWallpaper();
        base.OnExit(e);
    }
}
