using MagicTrackpad.Core.Gestures;
using MagicTrackpad.Core.Hid;
using MagicTrackpad.Core.Input;
using MagicTrackpad.Core.Settings;
using MagicTrackpad.Core.Touch;

namespace MagicTrackpad.Core;

/// <summary>
/// Top-level service: owns the HID device, gesture recognizer and input
/// injector. Create one instance, call <see cref="Start"/>, and dispose when done.
/// </summary>
public sealed class TrackpadService : IDisposable
{
    private readonly TrackpadDevice      _device;
    private readonly GestureRecognizer   _gestures;
    private readonly WindowsInputInjector _injector;

    public TrackpadSettings Settings { get; }

    public bool IsConnected => _device.IsConnected;

    public event EventHandler? DeviceConnected;
    public event EventHandler? DeviceDisconnected;

    public TrackpadService(TrackpadSettings? settings = null)
    {
        Settings  = settings ?? TrackpadSettings.Load();
        _device   = new TrackpadDevice();
        _gestures = new GestureRecognizer(Settings);
        _injector = new WindowsInputInjector(Settings);

        _device.ReportReceived  += OnReport;
        _device.Connected       += (_, _) => DeviceConnected?.Invoke(this, EventArgs.Empty);
        _device.Disconnected    += OnDeviceDisconnected;

        _gestures.Scroll     += (_, e) => _injector.Scroll(e);
        _gestures.Pinch      += (_, e) => _injector.Pinch(e);
        _gestures.Swipe      += (_, e) => _injector.Swipe(e);
        _gestures.Tap        += (_, e) => _injector.Tap(e);
        _gestures.ForceTouch += (_, e) => _injector.ForceTouch(e);
    }

    /// <summary>
    /// Opens the HID device. Returns false if no trackpad is found.
    /// </summary>
    public bool Start() => _device.Open();

    public void Stop() => _device.Close();

    public void Dispose()
    {
        _device.Dispose();
        _injector.Dispose();
    }

    private void OnReport(object? sender, RawTouchReport report)
    {
        _gestures.Process(report);
    }

    private void OnDeviceDisconnected(object? sender, EventArgs e)
    {
        DeviceDisconnected?.Invoke(this, EventArgs.Empty);

        // Auto-reconnect loop (every 3 s)
        Task.Run(async () =>
        {
            while (!_device.IsConnected)
            {
                await Task.Delay(3000);
                _device.Open();
            }
        });
    }
}
