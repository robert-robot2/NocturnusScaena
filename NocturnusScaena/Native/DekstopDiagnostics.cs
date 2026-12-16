using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace NocturnusScaena.Native;

/// <summary>
/// Temporary tool: writes a text report about the desktop window layout and which
/// window receives mouse clicks. Delete this file once the click problem is solved.
/// </summary>
public static class DesktopDiagnostics
{
    private const int GWL_EXSTYLE = -20;
    private const uint GW_CHILD = 5;
    private const uint GW_HWNDNEXT = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    public static void WriteReport(IntPtr ourWindow)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "NocturnusScaena");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "desktop-diagnostics.txt"), Build(ourWindow));
        }
        catch
        {
            // Diagnostics must never crash the app.
        }
    }

    private static string Build(IntPtr ourWindow)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Windows version: {Environment.OSVersion.Version}");
        sb.AppendLine();
        sb.AppendLine("Top-level desktop windows, front to back:");

        EnumWindows((top, _) =>
        {
            var cls = ClassOf(top);
            if (cls is "Progman" or "WorkerW")
            {
                sb.AppendLine($"  {cls} 0x{top:X} visible={IsWindowVisible(top)} rect={RectOf(top)}");
                for (var child = GetWindow(top, GW_CHILD); child != IntPtr.Zero; child = GetWindow(child, GW_HWNDNEXT))
                {
                    sb.AppendLine($"      child {ClassOf(child)} 0x{child:X} visible={IsWindowVisible(child)} rect={RectOf(child)}");
                }
            }
            return true;
        }, IntPtr.Zero);

        sb.AppendLine();
        var parent = GetParent(ourWindow);
        sb.AppendLine($"Our window: 0x{ourWindow:X}, parent = {ClassOf(parent)} 0x{parent:X}, " +
                      $"extended style = 0x{GetWindowLongPtr(ourWindow, GWL_EXSTYLE).ToInt64():X}, rect = {RectOf(ourWindow)}");

        sb.AppendLine();
        sb.AppendLine("Window that receives the mouse at each point (innermost first):");
        foreach (var (name, x, y) in new[] { ("Recycle Bin icon", 38, 30), ("empty desktop area", 1500, 300) })
        {
            var hit = WindowFromPoint(new POINT { X = x, Y = y });
            sb.AppendLine($"  {name} ({x},{y}): {ChainOf(hit)}");
        }

        return sb.ToString();
    }

    private static string ChainOf(IntPtr window)
    {
        var parts = new List<string>();
        for (var h = window; h != IntPtr.Zero && parts.Count < 12; h = GetParent(h))
        {
            GetWindowThreadProcessId(h, out var pid);
            using var process = System.Diagnostics.Process.GetProcessById((int)pid);
            parts.Add($"{ClassOf(h)}(0x{h:X}, {process.ProcessName} {pid}, rect {RectOf(h)})");
        }
        return string.Join(" < ", parts);
    }

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    private static string ClassOf(IntPtr window)
    {
        if (window == IntPtr.Zero) return "(none)";
        var text = new StringBuilder(256);
        GetClassName(window, text, text.Capacity);
        return text.ToString();
    }

    private static string RectOf(IntPtr window)
    {
        return GetWindowRect(window, out var r)
            ? $"{r.Left},{r.Top},{r.Right},{r.Bottom}"
            : "?";
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out RECT rect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll")]
    private static extern IntPtr GetParent(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
}