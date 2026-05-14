using HidLibrary;
using MagicTrackpad.Core.Touch;

namespace MagicTrackpad.Core.Hid;

/// <summary>
/// Manages the HID connection to a Magic Trackpad 3.
/// Raises <see cref="ReportReceived"/> for every raw touch report.
/// </summary>
public sealed class TrackpadDevice : IDisposable
{
    private HidDevice? _device;
    private bool _running;
    private Thread? _readThread;

    public event EventHandler<RawTouchReport>? ReportReceived;
    public event EventHandler? Connected;
    public event EventHandler? Disconnected;

    public bool IsConnected => _device?.IsConnected ?? false;

    // ── Discovery ────────────────────────────────────────────────────────────

    public static IEnumerable<HidDevice> FindDevices()
    {
        var bt  = HidDevices.Enumerate(HidConstants.AppleVendorId, HidConstants.MagicTrackpad3Bt);
        var usb = HidDevices.Enumerate(HidConstants.AppleVendorId, HidConstants.MagicTrackpad3Usb);
        return bt.Concat(usb);
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public bool Open()
    {
        var devices = FindDevices().ToList();
        if (devices.Count == 0)
            return false;

        _device = devices[0];
        _device.OpenDevice();

        if (!_device.IsConnected)
            return false;

        EnableMultitouch();

        _running = true;
        _readThread = new Thread(ReadLoop) { IsBackground = true, Name = "TrackpadHidRead" };
        _readThread.Start();

        Connected?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Close()
    {
        _running = false;
        _readThread?.Join(500);
        _device?.CloseDevice();
        _device = null;
        Disconnected?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => Close();

    // ── Private ───────────────────────────────────────────────────────────────

    private void EnableMultitouch()
    {
        if (_device == null) return;
        var report = _device.CreateReport();
        report.ReportId = HidConstants.ReportIdDeviceConfig;
        report.Data[0]  = HidConstants.EnableMultitouchPayload[0];
        report.Data[1]  = HidConstants.EnableMultitouchPayload[1];
        _device.WriteFeatureData(report.Data);
    }

    private void ReadLoop()
    {
        while (_running && _device != null && _device.IsConnected)
        {
            var report = _device.ReadReport(timeout: 100);
            if (report.ReadStatus == HidDeviceData.ReadStatus.Success)
                OnReport(report.Data);
        }

        if (_running) // device disconnected unexpectedly
            Disconnected?.Invoke(this, EventArgs.Empty);
    }

    private void OnReport(byte[] data)
    {
        if (data.Length < 2) return;
        byte reportId = data[0];
        if (reportId != HidConstants.ReportIdTouchData) return;

        var parsed = RawTouchReportParser.Parse(data);
        if (parsed != null)
            ReportReceived?.Invoke(this, parsed);
    }
}
