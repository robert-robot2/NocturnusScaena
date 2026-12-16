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
    // Shared service container. Both Blazor views (wallpaper and settings) use it,
    // so they share the same SettingsService instance.
    public static IServiceProvider Services { get; private set; } = null!;

    private WallpaperWindow? _wallpaperWindow;
    private SettingsWindow? _settingsWindow;
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
        services.AddSingleton<SettingsService>();
        Services = services.BuildServiceProvider();

        _wallpaperWindow = new WallpaperWindow();
        _wallpaperWindow.Show();

        CreateTrayIcon();
    }

    private void CreateTrayIcon()
    {
        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += (_, _) => ShowSettings();

        var quitItem = new MenuItem { Header = "Quit" };
        quitItem.Click += (_, _) => Shutdown();

        var menu = new ContextMenu();
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(quitItem);

        using var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/tray.ico")).Stream;

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Nocturnus Scaena",
            Icon = new System.Drawing.Icon(iconStream),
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
        _trayIcon?.Dispose();
        DesktopHost.RefreshWallpaper();
        base.OnExit(e);
    }
}