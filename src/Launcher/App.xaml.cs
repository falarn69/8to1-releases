using System.Configuration;
using System.Data;
using System.Windows;

namespace LauncherLab;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (!e.Args.Contains("--direct-self-test")) { base.OnStartup(e); return; }
        using var timeout = new CancellationTokenSource(25000);
        try { Task.Run(() => DirectSelfTest.Run(timeout.Token)).GetAwaiter().GetResult(); Shutdown(0); }
        catch { Shutdown(1); }
    }
}