# Nocturnus Scaena update 1: Icons, Monitors and Pausing, Stars and Clouds

Copy these files over your project, same folders. Rebuild.

## Files
New:
- app.manifest
- Assets/NocturnusScaena.ico
- Native/Displays.cs
- wwwroot/img/stars-tile.png
- wwwroot/img/clouds-tile.png

Replaced:
- NocturnusScaena.csproj  (adds ApplicationIcon, ApplicationManifest, swaps tray.ico for the new .ico)
- App.xaml.cs
- Native/DesktopHost.cs
- Services/MonitorService.cs
- Services/PauseService.cs
- Services/SettingsService.cs
- Windows/WallpaperWindow.xaml.cs
- Windows/SettingsWindow.xaml
- Pages/Wallpaper.razor
- Pages/Settings.razor
- wwwroot/css/Wallpaper.css

Untouched: WallpaperWindow.xaml, SettingsWindow.xaml.cs, DekstopDiagnostics.cs, index.html, Settings.css, skyline.png.
Assets/tray.ico is no longer used. Delete it once the build works.

## What changed
Icons
- Exe, Settings window and tray all use NocturnusScaena.ico.
- Tray asks Windows for its exact icon size, so it picks the hand-tuned 16/20/24/32 version.

Monitors
- One wallpaper window per screen, placed with real pixel coordinates (works with a monitor left of or above the primary).
- Plug, unplug, move or change resolution and the windows follow (waits 0.8 s for Windows to settle).
- app.manifest turns on per-monitor DPI so mixed-scaling setups report true pixels.
- ShutdownMode is now OnExplicitShutdown: the app ends only on Quit, never because the last window closed.
- On exit every wallpaper window is closed, then the tray, then the normal wallpaper is refreshed.

Pausing
- Checks once a second. If the foreground window has no title bar and covers a whole monitor, that monitor's wallpaper window is hidden. Hidden web view = no frames = GPU free.
- Other monitors keep animating.
- Settings: new switch "Pause when a game is fullscreen" (on by default).
- Tray: new "Pause wallpaper" check item. Freezes the picture on every monitor but keeps it visible.

Stars and clouds
- Stars now slide left, one full screen every 10 minutes, and loop with no seam.
- New cloud layer (violet with pink underlight) slides faster, one screen every 4 min 20 s, so it reads as nearer.
- Both layers sit behind the skyline picture, so they will still fit when the three-layer PNG phase lands.
- Twinkle stars ride on the same track (110 per half, 220 total, same count as before).
- Animation switch, tray pause and fullscreen pause all freeze both layers.

## Checks to run
1. Icon: Explorer shows the moon on the exe. Tray icon is sharp. Settings title bar shows it.
2. Every monitor shows the wallpaper. Unplug one: its window goes, the others stay. Plug it back: it returns.
3. Start a game in fullscreen or borderless on one monitor. Task Manager, Details tab, add GPU column: msedgewebview2 rows for that monitor drop to about 0 %. The other monitor keeps moving. Alt-tab out and it resumes within a second.
4. A normal maximized window must NOT pause anything.
5. Tray > Pause wallpaper freezes everything. Untick and it moves again.
6. Stars and clouds drift. Settings > Animation off freezes them.

## Known limits
- The fullscreen test is "no title bar and covers the monitor". A fullscreen app that keeps a title bar will not trigger it.
- The taskbar glow draws on every monitor. If a monitor has no taskbar the glow floats at the bottom. Fix goes in the toggles phase.
- One web view per monitor, so memory use grows by one renderer per screen.
- Star tile is 2560 px wide. On a 4K screen the tile stars look slightly soft; the twinkling stars stay crisp.
