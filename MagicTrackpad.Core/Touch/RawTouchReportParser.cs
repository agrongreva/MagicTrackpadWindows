using MagicTrackpad.Core.Hid;

namespace MagicTrackpad.Core.Touch;

/// <summary>
/// Parses Apple Magic Trackpad 3 HID touch reports (report ID 0x11).
///
/// Report layout (starting at byte 1, after the report-ID byte):
///   Bytes 0-1  : timestamp (little-endian uint16, ~100 µs units)
///   Byte  2    : finger count
///   Bytes 3+   : per-finger records, each FINGER_RECORD_SIZE bytes
///
/// Per-finger record (14 bytes, all little-endian):
///   0      : contact ID
///   1      : touch flags  (bit 0 = touching, bit 2 = force touch active)
///   2-3    : raw X  (int16, range ~ ±3270)
///   4-5    : raw Y  (int16, range ~ ±2330)
///   6-7    : touch size major (uint16)
///   8-9    : touch size minor (uint16)
///   10     : orientation (int8, -90..90 degrees)
///   11     : pressure   (uint8, 0-255)
///   12-13  : force pressure (uint16, 0-4095 on MT3)
///
/// Note: Byte offsets are based on community reverse-engineering of the MT3
/// HID descriptor. If your firmware reports slightly different data, adjust
/// the offsets and FINGER_RECORD_SIZE accordingly.
/// </summary>
public static class RawTouchReportParser
{
    private const int HeaderSize       = 3;  // timestamp(2) + finger count(1)
    private const int FingerRecordSize = 14;

    public static RawTouchReport? Parse(byte[] data)
    {
        // data[0] = report ID, payload starts at data[1]
        if (data.Length < 1 + HeaderSize) return null;

        int offset = 1; // skip report ID
        // timestamp – not exposed publicly, but we skip it
        offset += 2;
        byte fingerCount = data[offset++];

        if (fingerCount == 0)
            return new RawTouchReport { Points = [] };

        if (data.Length < 1 + HeaderSize + fingerCount * FingerRecordSize)
            return null;

        var points = new List<TouchPoint>(fingerCount);
        for (int i = 0; i < fingerCount; i++)
        {
            int base_ = offset + i * FingerRecordSize;
            points.Add(ParseFinger(data, base_));
        }

        return new RawTouchReport { Points = points };
    }

    private static TouchPoint ParseFinger(byte[] d, int b)
    {
        byte contactId   = d[b];
        byte flags       = d[b + 1];
        bool isTouching  = (flags & 0x01) != 0;
        bool isForce     = (flags & 0x04) != 0;

        short rawX  = (short)(d[b + 2] | (d[b + 3] << 8));
        short rawY  = (short)(d[b + 4] | (d[b + 5] << 8));
        ushort major = (ushort)(d[b + 6] | (d[b + 7] << 8));
        ushort minor = (ushort)(d[b + 8] | (d[b + 9] << 8));
        sbyte orient = (sbyte)d[b + 10];
        byte pressure = d[b + 11];
        ushort force  = (ushort)(d[b + 12] | (d[b + 13] << 8));

        float nx = Normalize(rawX, HidConstants.RawXMin, HidConstants.RawXMax);
        float ny = Normalize(rawY, HidConstants.RawYMin, HidConstants.RawYMax);
        float np = pressure / 255f;
        float nf = isForce ? Math.Clamp(force / 4095f, 0f, 1f) : 0f;
        float nm = major / 4096f;
        float ni = minor / 4096f;

        return new TouchPoint
        {
            ContactId    = contactId,
            State        = isTouching ? TouchState.Move : TouchState.End,
            X            = nx,
            Y            = ny,
            Pressure     = np,
            ForcePressure= nf,
            MajorAxis    = nm,
            MinorAxis    = ni,
            Orientation  = orient,
        };
    }

    private static float Normalize(int value, int min, int max) =>
        Math.Clamp((value - min) / (float)(max - min), 0f, 1f);
}
