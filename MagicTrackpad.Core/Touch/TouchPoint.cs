namespace MagicTrackpad.Core.Touch;

public enum TouchState { Begin, Move, End, Stationary }

public sealed class TouchPoint
{
    public byte   ContactId  { get; init; }
    public TouchState State  { get; init; }

    /// <summary>Normalized [0,1] position on the trackpad surface.</summary>
    public float X { get; init; }
    public float Y { get; init; }

    /// <summary>Pressure in [0,1]. 0 = hover/light, 1 = max force.</summary>
    public float Pressure { get; init; }

    /// <summary>Force Touch pressure (MT3 only) in [0,1].</summary>
    public float ForcePressure { get; init; }

    /// <summary>Touch ellipse dimensions in normalized units.</summary>
    public float MajorAxis { get; init; }
    public float MinorAxis { get; init; }

    /// <summary>Orientation angle in degrees [-90, 90].</summary>
    public float Orientation { get; init; }

    public override string ToString() =>
        $"[{ContactId}] {State} ({X:F3},{Y:F3}) P={Pressure:F2} F={ForcePressure:F2}";
}
