using System.Runtime.InteropServices;

namespace MagicTrackpad.Core.Input;

internal static class NativeMethods
{
    // ── SendInput ─────────────────────────────────────────────────────────────

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint nInputs, [In] INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    internal static extern int GetSystemMetrics(int nIndex);

    internal const int SM_CXSCREEN = 0;
    internal const int SM_CYSCREEN = 1;

    [StructLayout(LayoutKind.Sequential)]
    internal struct INPUT
    {
        internal uint Type;
        internal INPUTUNION Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct INPUTUNION
    {
        [FieldOffset(0)] internal MOUSEINPUT Mouse;
        [FieldOffset(0)] internal KEYBDINPUT Keyboard;
        [FieldOffset(0)] internal HARDWAREINPUT Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MOUSEINPUT
    {
        internal int   dx;
        internal int   dy;
        internal uint  mouseData;
        internal uint  dwFlags;
        internal uint  time;
        internal nint  dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KEYBDINPUT
    {
        internal ushort wVk;
        internal ushort wScan;
        internal uint   dwFlags;
        internal uint   time;
        internal nint   dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HARDWAREINPUT
    {
        internal uint  uMsg;
        internal ushort wParamL;
        internal ushort wParamH;
    }

    internal const uint INPUT_MOUSE    = 0;
    internal const uint INPUT_KEYBOARD = 1;

    internal const uint MOUSEEVENTF_MOVE        = 0x0001;
    internal const uint MOUSEEVENTF_LEFTDOWN    = 0x0002;
    internal const uint MOUSEEVENTF_LEFTUP      = 0x0004;
    internal const uint MOUSEEVENTF_RIGHTDOWN   = 0x0008;
    internal const uint MOUSEEVENTF_RIGHTUP     = 0x0010;
    internal const uint MOUSEEVENTF_WHEEL       = 0x0800;
    internal const uint MOUSEEVENTF_HWHEEL      = 0x1000;
    internal const uint MOUSEEVENTF_ABSOLUTE    = 0x8000;
    internal const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;

    internal const int WHEEL_DELTA = 120;

    // ── Touch injection ───────────────────────────────────────────────────────

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool InitializeTouchInjection(uint maxCount, uint dwMode);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool InjectTouchInput(uint count,
        [In] POINTER_TOUCH_INFO[] contacts);

    internal const uint TOUCH_FEEDBACK_DEFAULT = 0x1;
    internal const uint TOUCH_FEEDBACK_INDIRECT = 0x2;

    internal const uint POINTER_FLAG_NONE      = 0x00000000;
    internal const uint POINTER_FLAG_NEW       = 0x00000001;
    internal const uint POINTER_FLAG_INRANGE   = 0x00000002;
    internal const uint POINTER_FLAG_INCONTACT = 0x00000004;
    internal const uint POINTER_FLAG_FIRSTBUTTON = 0x00000010;
    internal const uint POINTER_FLAG_UP        = 0x00040000;
    internal const uint POINTER_FLAG_DOWN      = 0x00010000;
    internal const uint POINTER_FLAG_UPDATE    = 0x00020000;
    internal const uint POINTER_FLAG_PRIMARY   = 0x00002000;
    internal const uint POINTER_FLAG_CANCELLED = 0x00008000;

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINTER_INFO
    {
        internal uint          pointerType;
        internal uint          pointerId;
        internal uint          frameId;
        internal uint          pointerFlags;
        internal nint          sourceDevice;
        internal nint          hwndTarget;
        internal POINT         ptPixelLocation;
        internal POINT         ptHimetricLocation;
        internal POINT         ptPixelLocationRaw;
        internal POINT         ptHimetricLocationRaw;
        internal uint          dwTime;
        internal uint          historyCount;
        internal int           InputData;
        internal uint          dwKeyStates;
        internal ulong         PerformanceCount;
        internal uint          ButtonChangeType;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINTER_TOUCH_INFO
    {
        internal POINTER_INFO pointerInfo;
        internal uint         touchFlags;
        internal uint         touchMask;
        internal RECT         rcContact;
        internal RECT         rcContactRaw;
        internal uint         orientation;
        internal uint         pressure;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT { internal int X; internal int Y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT { internal int left, top, right, bottom; }

    internal const uint PT_TOUCH        = 0x00000002;
    internal const uint TOUCH_MASK_NONE = 0x00000000;
    internal const uint TOUCH_MASK_CONTACTAREA = 0x00000001;
    internal const uint TOUCH_MASK_ORIENTATION = 0x00000002;
    internal const uint TOUCH_MASK_PRESSURE    = 0x00000004;

    // ── Virtual key codes (for gesture shortcuts) ─────────────────────────────

    internal const ushort VK_LWIN   = 0x5B;
    internal const ushort VK_TAB    = 0x09;
    internal const ushort VK_LEFT   = 0x25;
    internal const ushort VK_RIGHT  = 0x27;
    internal const ushort VK_LCTRL  = 0xA2;
    internal const ushort VK_LSHIFT = 0xA0;

    internal const uint KEYEVENTF_KEYDOWN = 0x0000;
    internal const uint KEYEVENTF_KEYUP   = 0x0002;
}
