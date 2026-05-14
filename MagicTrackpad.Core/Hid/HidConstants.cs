namespace MagicTrackpad.Core.Hid;

public static class HidConstants
{
    public const int AppleVendorId   = 0x05AC;
    public const int MagicTrackpad3Bt  = 0x0275; // Bluetooth
    public const int MagicTrackpad3Usb = 0x0274; // USB

    // HID report IDs used by Magic Trackpad 3
    public const byte ReportIdTouchData    = 0x11;
    public const byte ReportIdDeviceConfig = 0x02;

    // Feature report to enable multitouch mode
    public static readonly byte[] EnableMultitouchPayload = { 0x02, 0x01 };

    // Physical surface dimensions of Magic Trackpad 3 (units: 0.01 mm)
    public const float SurfaceWidthMm  = 160.0f;
    public const float SurfaceHeightMm = 115.0f;

    // Raw coordinate range from HID reports
    public const int RawXMin = -3270;
    public const int RawXMax =  3270;
    public const int RawYMin = -2330;
    public const int RawYMax =  2330;
}
