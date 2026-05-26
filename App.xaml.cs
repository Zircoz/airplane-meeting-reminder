using WpfApp = System.Windows.Application;
using System.Windows;

namespace MeetingReminder;

public partial class App : WpfApp
{
    private AppController? _controller;
    private TrayIconController? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Logger.IsEnabled = Settings.LoggingEnabled;
        Logger.Info("=== MeetingReminder starting ===");
        _controller = new AppController();
        _tray = new TrayIconController(_controller);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logger.Info("=== MeetingReminder stopping ===");
        _tray?.Dispose();
        base.OnExit(e);
    }
}
