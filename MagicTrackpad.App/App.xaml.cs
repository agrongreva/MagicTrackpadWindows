using System.Windows;
using MagicTrackpad.Core;
using MagicTrackpad.Core.Settings;

// Alias away the WinForms Application so the WPF partial class is unambiguous
using WinFormsApp = System.Windows.Forms.Application;

namespace MagicTrackpad.App;

public partial class App : System.Windows.Application
{
    private TrackpadService? _service;
    private TrayIconManager? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var settings = TrackpadSettings.Load();
        _service = new TrackpadService(settings);
        _tray    = new TrayIconManager(_service);

        bool connected = _service.Start();
        _tray.UpdateStatus(connected);

        _service.DeviceConnected    += (_, _) => _tray.UpdateStatus(true);
        _service.DeviceDisconnected += (_, _) => _tray.UpdateStatus(false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _service?.Settings.Save();
        _service?.Dispose();
        _tray?.Dispose();
        base.OnExit(e);
    }
}
