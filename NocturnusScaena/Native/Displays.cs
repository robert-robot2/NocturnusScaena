using System.Runtime.InteropServices;

namespace NocturnusScaena.Native;

/// <summary>One screen. Position and size are physical pixels on the virtual desktop.</summary>
public readonly record struct MonitorInfo(string DeviceName, int X, int Y, int Width, int Height, bool IsPrimary);

/// <summary>
/// Finds the screens that are connected right now. Needs the per-monitor DPI setting in
/// app.manifest, otherwise Windows hands back scaled coordinates on mixed-DPI setups.
/// </summary>
public static class Displays
{
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const uint MONITORINFOF_PRIMARY = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr dc, ref RECT rect, IntPtr data);

    public static IReadOnlyList<MonitorInfo> GetAll()
    {
        var list = new List<MonitorInfo>();

        MonitorEnumProc callback = (IntPtr monitor, IntPtr dc, ref RECT rect, IntPtr data) =>
        {
            if (TryRead(monitor, out var info)) list.Add(info);
            return true;
        };

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return list;
    }

    /// <summary>The screen that holds most of the given window, or null if Windows cannot say.</summary>
    public static MonitorInfo? FromWindow(IntPtr window)
    {
        var monitor = MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST);
        return TryRead(monitor, out var info) ? info : null;
    }

    private static bool TryRead(IntPtr monitor, out MonitorInfo info)
    {
        var raw = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref raw))
        {
            info = default;
            return false;
        }

        info = new MonitorInfo(
            raw.szDevice,
            raw.rcMonitor.Left,
            raw.rcMonitor.Top,
            raw.rcMonitor.Right - raw.rcMonitor.Left,
            raw.rcMonitor.Bottom - raw.rcMonitor.Top,
            (raw.dwFlags & MONITORINFOF_PRIMARY) != 0);
        return true;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFOEX info);
}
