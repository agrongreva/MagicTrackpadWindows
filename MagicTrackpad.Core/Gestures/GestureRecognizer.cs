using MagicTrackpad.Core.Settings;
using MagicTrackpad.Core.Touch;

namespace MagicTrackpad.Core.Gestures;

/// <summary>
/// Stateful gesture recognizer. Feed each <see cref="RawTouchReport"/> via
/// <see cref="Process"/> and subscribe to the events you care about.
/// </summary>
public sealed class GestureRecognizer
{
    private readonly TrackpadSettings _settings;

    // scroll
    private float _prevScrollX, _prevScrollY;

    // pinch
    private float _prevPinchDist;

    // tap detection
    private DateTime _touchDownTime;
    private float _tapStartX, _tapStartY;
    private int  _tapFingers;
    private bool _touchActive;
    private bool _gestureLocked; // true once a scroll/pinch/swipe is detected this touch

    // swipe
    private float _swipeStartX, _swipeStartY;

    // force touch
    private bool _forceTouchFired;

    // thresholds
    private const float TapMaxMovement  = 0.015f;
    private const float TapMaxSeconds   = 0.3f;
    private const float ScrollThreshold = 0.002f;
    private const float SwipeMinDist    = 0.25f;
    private const float ForceTouchMin   = 0.4f;

    public event EventHandler<ScrollEventArgs>?     Scroll;
    public event EventHandler<PinchEventArgs>?      Pinch;
    public event EventHandler<SwipeEventArgs>?      Swipe;
    public event EventHandler<TapEventArgs>?        Tap;
    public event EventHandler<ForceTouchEventArgs>? ForceTouch;

    public GestureRecognizer(TrackpadSettings settings)
    {
        _settings = settings;
    }

    public void Process(RawTouchReport report)
    {
        var active = report.Points.Where(p => p.State != TouchState.End).ToList();
        int n = active.Count;

        HandleTouchLifecycle(active, report);

        if (!_touchActive || _gestureLocked && n == 0) return;

        if (n >= 1)
            HandleForceTouch(active);

        if (n == 2 && _settings.PinchZoomEnabled)
            HandlePinch(active);
        else
            _prevPinchDist = 0;

        if (n >= 2 && _settings.ScrollEnabled)
            HandleScroll(active);

        if (n >= 3 && _settings.SwipeGesturesEnabled)
            HandleSwipe(active, n);
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void HandleTouchLifecycle(List<TouchPoint> active, RawTouchReport report)
    {
        bool anyEnd = report.Points.Any(p => p.State == TouchState.End);

        if (!_touchActive && active.Count > 0)
        {
            _touchActive   = true;
            _gestureLocked = false;
            _forceTouchFired = false;
            _touchDownTime = DateTime.UtcNow;
            _tapFingers    = active.Count;
            _tapStartX     = active.Average(p => p.X);
            _tapStartY     = active.Average(p => p.Y);
            _swipeStartX   = _tapStartX;
            _swipeStartY   = _tapStartY;
            _prevScrollX   = _tapStartX;
            _prevScrollY   = _tapStartY;
            _prevPinchDist = 0;
        }

        if (_touchActive && active.Count == 0 && anyEnd)
        {
            // all fingers lifted — check for tap
            if (!_gestureLocked && _settings.TapToClickEnabled)
                TryFireTap();
            _touchActive = false;
        }
    }

    // ── Scroll ────────────────────────────────────────────────────────────────

    private void HandleScroll(List<TouchPoint> active)
    {
        float cx = active.Average(p => p.X);
        float cy = active.Average(p => p.Y);

        float dx = cx - _prevScrollX;
        float dy = cy - _prevScrollY;

        _prevScrollX = cx;
        _prevScrollY = cy;

        if (MathF.Abs(dx) < ScrollThreshold && MathF.Abs(dy) < ScrollThreshold) return;

        _gestureLocked = true;

        float speed = _settings.ScrollSpeed;
        float finalDx = _settings.NaturalScrolling ? dx * speed : -dx * speed;
        float finalDy = _settings.NaturalScrolling ? dy * speed : -dy * speed;

        Scroll?.Invoke(this, new ScrollEventArgs { DeltaX = finalDx, DeltaY = finalDy });
    }

    // ── Pinch ─────────────────────────────────────────────────────────────────

    private void HandlePinch(List<TouchPoint> active)
    {
        float dist = Distance(active[0], active[1]);

        if (_prevPinchDist == 0)
        {
            _prevPinchDist = dist;
            return;
        }

        float scale = dist / _prevPinchDist;
        _prevPinchDist = dist;

        if (MathF.Abs(scale - 1f) < 0.005f) return;

        _gestureLocked = true;
        float cx = (active[0].X + active[1].X) / 2f;
        float cy = (active[0].Y + active[1].Y) / 2f;
        Pinch?.Invoke(this, new PinchEventArgs { Scale = scale, CenterX = cx, CenterY = cy });
    }

    // ── Swipe ─────────────────────────────────────────────────────────────────

    private void HandleSwipe(List<TouchPoint> active, int fingerCount)
    {
        float cx = active.Average(p => p.X);
        float cy = active.Average(p => p.Y);

        float dx = cx - _swipeStartX;
        float dy = cy - _swipeStartY;
        float dist = MathF.Sqrt(dx * dx + dy * dy);

        if (dist < SwipeMinDist) return;

        _gestureLocked = true;
        _swipeStartX = cx;
        _swipeStartY = cy;

        SwipeDirection dir;
        if (MathF.Abs(dx) >= MathF.Abs(dy))
            dir = dx > 0 ? SwipeDirection.Right : SwipeDirection.Left;
        else
            dir = dy > 0 ? SwipeDirection.Down : SwipeDirection.Up;

        Swipe?.Invoke(this, new SwipeEventArgs { Direction = dir, FingerCount = fingerCount });
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    private void TryFireTap()
    {
        double elapsed = (DateTime.UtcNow - _touchDownTime).TotalSeconds;
        if (elapsed > TapMaxSeconds) return;

        Tap?.Invoke(this, new TapEventArgs
        {
            FingerCount = _tapFingers,
            X = _tapStartX,
            Y = _tapStartY,
        });
    }

    // ── Force Touch ───────────────────────────────────────────────────────────

    private void HandleForceTouch(List<TouchPoint> active)
    {
        if (!_settings.ForceTouchEnabled || _forceTouchFired) return;

        var p = active[0];
        float threshold = _settings.ForceTouchThreshold;

        if (p.ForcePressure >= Math.Max(ForceTouchMin, threshold))
        {
            _forceTouchFired = true;
            ForceTouch?.Invoke(this, new ForceTouchEventArgs
            {
                Pressure = p.ForcePressure,
                X = p.X,
                Y = p.Y,
            });
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static float Distance(TouchPoint a, TouchPoint b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
