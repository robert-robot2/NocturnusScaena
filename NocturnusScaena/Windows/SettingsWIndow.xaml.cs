using System.Windows;

namespace NocturnusScaena.Windows;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        // The BlazorWebView reads its services from this resource.
        Resources.Add("services", App.Services);
        InitializeComponent();
    }
}