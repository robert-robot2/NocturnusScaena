using System.Runtime.InteropServices;

namespace NocturnusScaena.Native;

/// <summary>
/// Attaches a window to the desktop layer, behind the desktop icons.
/// </summary>
public static class DesktopHost
{
    private const uint SpawnWorkerMessage = 0x052C;
    private const uint SMTO_NORMAL = 0x0000;
    private const int GWL_STYLE = -16;
    private const long WS_CHILD = 0x40000000L;
    private const long WS_POPUP = 0x80000000L;
    private const long WS_VISIBLE = 0x10000000L;
    private const int SW_SHOW = 5;
    private const int SM_CXSMICON = 49;
    private const uint SPI_SETDESKWALLPAPER = 0x0014;
    private const uint SPIF_SENDWININICHANGE = 0x0002;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    /// <summary>Width and height Windows wants for a tray icon at the current scaling.</summary>
    public static int SmallIconSize => GetSystemMetrics(SM_CXSMICON);

    /// <summary>
    /// When the app starts at sign-in, Explorer may not have built the desktop yet.
    /// Waits until the desktop and taskbar windows exist, or until the timeout.
    /// </summary>
    public static bool WaitForShell(int timeoutMs)
    {
        long until = Environment.TickCount64 + timeoutMs;
        while (Environment.TickCount64 < until)
        {
            if (FindWindow("Progman", null) != IntPtr.Zero &&
                FindWindow("Shell_TrayWnd", null) != IntPtr.Zero)
                return true;

            Thread.Sleep(500);
        }
        return false;
    }

    /// <summary>Puts the window behind the desktop icons and covers the given monitor.</summary>
    public static void AttachToDesktop(IntPtr window, MonitorInfo monitor)
    {
        IntPtr parent = FindDesktopParent();

        // Turn the borderless popup window into a child window.
        long style = GetWindowLongPtr(window, GWL_STYLE).ToInt64();
        style = (style & ~WS_POPUP) | WS_CHILD | WS_VISIBLE;
        SetWindowLongPtr(window, GWL_STYLE, new IntPtr(style));

        SetParent(window, parent);

        Place(window, monitor);
        ShowWindow(window, SW_SHOW);
    }

    /// <summary>Moves and resizes an attached window so it covers the given monitor.</summary>
    public static void Place(IntPtr window, MonitorInfo monitor)
    {
        // Monitor positions are screen coordinates. A child window needs them
        // relative to its parent, which matters when a monitor sits left of or above the primary.
        var origin = new POINT { X = monitor.X, Y = monitor.Y };
        IntPtr parent = GetParent(window);
        if (parent != IntPtr.Zero) ScreenToClient(parent, ref origin);

        MoveWindow(window, origin.X, origin.Y, monitor.Width, monitor.Height, true);
    }

    /// <summary>
    /// Asks Windows to redraw the normal wallpaper. Called on exit so the desktop
    /// never stays black after the app closes. Best effort.
    /// </summary>
    public static void RefreshWallpaper()
    {
        SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, null, SPIF_SENDWININICHANGE);
    }

    private static IntPtr FindDesktopParent()
    {
        IntPtr progman = FindWindow("Progman", null);

        // Ask Explorer to create the WorkerW layer that sits behind the icons.
        SendMessageTimeout(progman, SpawnWorkerMessage, new IntPtr(0xD), new IntPtr(1),
            SMTO_NORMAL, 1000, out _);

        // Classic layout: a top-level WorkerW follows the window that holds the icons.
        IntPtr workerW = IntPtr.Zero;
        EnumWindows((top, _) =>
        {
            if (FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                workerW = FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
            }
            return true;
        }, IntPtr.Zero);
        if (workerW != IntPtr.Zero) return workerW;

        // Newer Windows 11 layout: the WorkerW is a child of Progman.
        workerW = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        if (workerW != IntPtr.Zero) return workerW;

        return progman;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam,
        uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

    [DllImport("user32.dll")]
    private static extern IntPtr GetParent(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(IntPtr window, ref POINT point);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr newValue);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int width, int height, bool repaint);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, string? value, uint flags);
}
