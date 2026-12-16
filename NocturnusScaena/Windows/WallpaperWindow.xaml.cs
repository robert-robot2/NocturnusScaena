using System.Windows;
using System.Windows.Interop;
using NocturnusScaena.Native;

namespace NocturnusScaena.Windows;

public partial class WallpaperWindow : Window
{
    public WallpaperWindow()
    {
        // The BlazorWebView reads its services from this resource.
        Resources.Add("services", App.Services);

        InitializeComponent();

        // Once the window handle exists, move the window behind the desktop icons.
        Web.BlazorWebViewInitialized += (_, _) =>
           DesktopHost.AttachToDesktop(new WindowInteropHelper(this).Handle);
        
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
}