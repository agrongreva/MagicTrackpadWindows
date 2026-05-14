namespace MagicTrackpad.Core.Gestures;

public enum SwipeDirection { Left, Right, Up, Down }

public sealed class ScrollEventArgs : EventArgs
{
    public float DeltaX { get; init; }
    public float DeltaY { get; init; }
}

public sealed class PinchEventArgs : EventArgs
{
    /// <summary>Scale factor relative to previous frame. >1 = expanding, <1 = contracting.</summary>
    public float Scale { get; init; }
    public float CenterX { get; init; }
    public float CenterY { get; init; }
}

public sealed class SwipeEventArgs : EventArgs
{
    public SwipeDirection Direction { get; init; }
    public int FingerCount { get; init; }
}

public sealed class TapEventArgs : EventArgs
{
    public int FingerCount { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
}

public sealed class ForceTouchEventArgs : EventArgs
{
    public float Pressure { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
}
