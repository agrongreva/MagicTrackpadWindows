namespace MagicTrackpad.Core.Touch;

public sealed class RawTouchReport
{
    public DateTime Timestamp    { get; init; } = DateTime.UtcNow;
    public IReadOnlyList<TouchPoint> Points { get; init; } = [];
    public int ActiveFingers => Points.Count(p => p.State != TouchState.End);
}
