using MagicTrackpad.Core.Gestures;
using MagicTrackpad.Core.Settings;
using MagicTrackpad.Core.Touch;
using static MagicTrackpad.Core.Input.NativeMethods;

namespace MagicTrackpad.Core.Input;

/// <summary>
/// Translates gesture events and raw touch points into Windows input events.
/// </summary>
public sealed class WindowsInputInjector : IDisposable
{
    private readonly TrackpadSettings _settings;
    private readonly int _screenW;
    private readonly int _screenH;

    // tracks injected touch points
    private readonly Dictionary<byte, uint> _activePointers = new();
    private uint _nextPointerId = 1;
    private bool _touchInjectionReady;

    public WindowsInputInjector(TrackpadSettings settings)
    {
        _settings = settings;
        _screenW = GetSystemMetrics(SM_CXSCREEN);
        _screenH = GetSystemMetrics(SM_CYSCREEN);
        _touchInjectionReady = InitializeTouchInjection(10, TOUCH_FEEDBACK_INDIRECT);
    }

    public void Dispose() { /* nothing to release */ }

    // ── Pointer movement (1-finger) ───────────────────────────────────────────

    public void MovePointer(float dx, float dy)
    {
        float speed = _settings.PointerSpeed;
        var input = new INPUT
        {
            Type = INPUT_MOUSE,
            Data = new INPUTUNION
            {
                Mouse = new MOUSEINPUT
                {
                    dx = (int)(dx * speed * 30),
                    dy = (int)(dy * speed * 30),
                    dwFlags = MOUSEEVENTF_MOVE,
                }
            }
        };
        SendInput(1, [input], Marshal.SizeOf<INPUT>());
    }

    // ── Scroll ────────────────────────────────────────────────────────────────

    public void Scroll(ScrollEventArgs e)
    {
        if (!_settings.ScrollEnabled) return;

        var inputs = new List<INPUT>();

        if (MathF.Abs(e.DeltaY) > 0.001f)
            inputs.Add(MakeWheel(MOUSEEVENTF_WHEEL, (int)(e.DeltaY * WHEEL_DELTA * 3)));

        if (MathF.Abs(e.DeltaX) > 0.001f)
            inputs.Add(MakeWheel(MOUSEEVENTF_HWHEEL, (int)(e.DeltaX * WHEEL_DELTA * 3)));

        if (inputs.Count > 0)
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    // ── Pinch-to-zoom ─────────────────────────────────────────────────────────

    public void Pinch(PinchEventArgs e)
    {
        if (!_settings.PinchZoomEnabled) return;

        // Simulate Ctrl + scroll wheel (universal zoom shortcut)
        float delta = (e.Scale - 1f) * WHEEL_DELTA * 5;
        var inputs = new[]
        {
            MakeKey(VK_LCTRL, KEYEVENTF_KEYDOWN),
            MakeWheel(MOUSEEVENTF_WHEEL, (int)delta),
            MakeKey(VK_LCTRL, KEYEVENTF_KEYUP),
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    // ── 3-/4-finger swipe ────────────────────────────────────────────────────

    public void Swipe(SwipeEventArgs e)
    {
        if (!_settings.SwipeGesturesEnabled) return;

        if (e.FingerCount == 3)
            HandleThreeFingerSwipe(e.Direction);
        else if (e.FingerCount >= 4)
            HandleFourFingerSwipe(e.Direction);
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    public void Tap(TapEventArgs e)
    {
        if (!_settings.TapToClickEnabled) return;

        if (e.FingerCount == 1)
            LeftClick();
        else if (e.FingerCount == 2)
            RightClick();
    }

    // ── Force Touch ───────────────────────────────────────────────────────────

    public void ForceTouch(ForceTouchEventArgs e)
    {
        if (!_settings.ForceTouchEnabled) return;
        RightClick(); // default: force touch = right click (like macOS force click = look up)
    }

    // ── Touch injection (passes raw multitouch to Windows) ────────────────────

    public void InjectTouchPoints(IReadOnlyList<TouchPoint> points)
    {
        if (!_touchInjectionReady) return;

        var contacts = new List<POINTER_TOUCH_INFO>();

        foreach (var pt in points)
        {
            bool isNew = !_activePointers.ContainsKey(pt.ContactId);
            bool isEnd = pt.State == TouchState.End;

            uint pid;
            if (isNew && !isEnd)
            {
                pid = _nextPointerId++;
                _activePointers[pt.ContactId] = pid;
            }
            else if (_activePointers.TryGetValue(pt.ContactId, out pid))
            {
                if (isEnd) _activePointers.Remove(pt.ContactId);
            }
            else continue;

            int sx = (int)(pt.X * _screenW);
            int sy = (int)(pt.Y * _screenH);

            uint flags = POINTER_FLAG_INRANGE;
            if (isNew)  flags |= POINTER_FLAG_DOWN | POINTER_FLAG_NEW;
            else if (isEnd) flags = POINTER_FLAG_UP;
            else        flags |= POINTER_FLAG_INCONTACT | POINTER_FLAG_UPDATE;

            if (pid == 1) flags |= POINTER_FLAG_PRIMARY;

            var contact = new POINTER_TOUCH_INFO
            {
                pointerInfo = new POINTER_INFO
                {
                    pointerType     = PT_TOUCH,
                    pointerId       = pid,
                    pointerFlags    = flags,
                    ptPixelLocation = new POINT { X = sx, Y = sy },
                },
                touchMask   = TOUCH_MASK_CONTACTAREA | TOUCH_MASK_PRESSURE,
                rcContact   = new RECT { left = sx - 10, top = sy - 10, right = sx + 10, bottom = sy + 10 },
                pressure    = (uint)(pt.Pressure * 1024),
                orientation = (uint)(pt.Orientation + 90),
            };
            contacts.Add(contact);
        }

        if (contacts.Count > 0)
            InjectTouchInput((uint)contacts.Count, contacts.ToArray());
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private void HandleThreeFingerSwipe(SwipeDirection dir)
    {
        // Windows 11: Win+Tab (task view), Win+Left/Right (snap), Win+Up/Down
        switch (dir)
        {
            case SwipeDirection.Up:
                PressKeys(VK_LWIN, VK_TAB);
                break;
            case SwipeDirection.Down:
                PressKeys(VK_LWIN, VK_TAB);
                break;
            case SwipeDirection.Left:
                PressKeys(VK_LWIN, VK_LEFT);
                break;
            case SwipeDirection.Right:
                PressKeys(VK_LWIN, VK_RIGHT);
                break;
        }
    }

    private void HandleFourFingerSwipe(SwipeDirection dir)
    {
        // Win+Ctrl+Left/Right for virtual desktop switching
        switch (dir)
        {
            case SwipeDirection.Left:
                PressKeys(VK_LCTRL, VK_LWIN, VK_LEFT);
                break;
            case SwipeDirection.Right:
                PressKeys(VK_LCTRL, VK_LWIN, VK_RIGHT);
                break;
        }
    }

    private void LeftClick()
    {
        var inputs = new[]
        {
            MakeMouse(MOUSEEVENTF_LEFTDOWN),
            MakeMouse(MOUSEEVENTF_LEFTUP),
        };
        SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }

    private void RightClick()
    {
        var inputs = new[]
        {
            MakeMouse(MOUSEEVENTF_RIGHTDOWN),
            MakeMouse(MOUSEEVENTF_RIGHTUP),
        };
        SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }

    private void PressKeys(params ushort[] vks)
    {
        var downs = vks.Select(k => MakeKey(k, KEYEVENTF_KEYDOWN)).ToArray();
        var ups   = vks.Reverse().Select(k => MakeKey(k, KEYEVENTF_KEYUP)).ToArray();
        var all   = downs.Concat(ups).ToArray();
        SendInput((uint)all.Length, all, Marshal.SizeOf<INPUT>());
    }

    private static INPUT MakeWheel(uint flag, int delta) => new()
    {
        Type = INPUT_MOUSE,
        Data = new INPUTUNION { Mouse = new MOUSEINPUT { mouseData = (uint)delta, dwFlags = flag } }
    };

    private static INPUT MakeMouse(uint flag) => new()
    {
        Type = INPUT_MOUSE,
        Data = new INPUTUNION { Mouse = new MOUSEINPUT { dwFlags = flag } }
    };

    private static INPUT MakeKey(ushort vk, uint flags) => new()
    {
        Type = INPUT_KEYBOARD,
        Data = new INPUTUNION { Keyboard = new KEYBDINPUT { wVk = vk, dwFlags = flags } }
    };
}

// Shim so we can use Marshal.SizeOf<T> without a using statement collision
file static class Marshal
{
    public static int SizeOf<T>() => System.Runtime.InteropServices.Marshal.SizeOf(typeof(T));
}
