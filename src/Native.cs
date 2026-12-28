using System;
using System.Runtime.InteropServices;
using System.Text;

internal static class Native
{
    internal const int Wheel = 0x020A, LowLevelMouse = 14;
    internal const uint Foreground = 3, Root = 2;
    internal const uint Keyboard = 1, KeyUp = 2;
    internal const ushort Plus = 0xBB, Minus = 0xBD, Add = 0x6B, Subtract = 0x6D;
    internal const int Ctrl = 0x11, Shift = 0x10, Alt = 0x12, LeftWin = 0x5B, RightWin = 0x5C;
    internal const uint QueryLimitedInformation = 0x1000;
    internal const int NoPackage = 15700, InvalidHook = 1404, GeneralFailure = 31;

    [StructLayout(LayoutKind.Sequential)]
    internal struct PointXY { internal int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseEvent
    {
        internal PointXY pt;
        internal uint data, flags, time;
        internal UIntPtr extra;
    }

    // Even for keyboard input, the INPUT union must fit MOUSEINPUT on both
    // 32-bit and 64-bit Windows. Let the CLR align the pointer-sized fields.
    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        internal int x, y;
        internal uint data, flags, time;
        internal UIntPtr extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyInput
    {
        internal ushort key, scan;
        internal uint flags, time;
        internal UIntPtr extra;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct Payload
    {
        [FieldOffset(0)] internal MouseInput mouse;
        [FieldOffset(0)] internal KeyInput keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Input { internal uint type; internal Payload payload; }

    internal delegate IntPtr MouseProc(int code, IntPtr message, IntPtr param);
    internal delegate void FocusProc(IntPtr hook, uint ev, IntPtr window, int obj, int child, uint thread, uint time);
    internal delegate bool EnumProc(IntPtr window, IntPtr param);

    [DllImport("user32.dll")]
    internal static extern bool EnumWindows(EnumProc cb, IntPtr param);

    [DllImport("user32.dll")]
    internal static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    internal static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern IntPtr WindowFromPoint(PointXY point);

    [DllImport("user32.dll")]
    internal static extern IntPtr GetAncestor(IntPtr window, uint flag);

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int GetClassName(IntPtr window, StringBuilder text, int length);

    [DllImport("user32.dll")]
    internal static extern short GetAsyncKeyState(int vk);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, FocusProc cb,
        uint pid, uint thread, uint flags);

    [DllImport("user32.dll")]
    internal static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr SetWindowsHookEx(int id, MouseProc cb, IntPtr module, uint thread);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    internal static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr msg, IntPtr data);

    [DllImport("user32.dll")]
    internal static extern uint SendInput(uint count, [In] Input[] inputs, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr GetModuleHandle(string module);

    [DllImport("kernel32.dll")]
    internal static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

    [DllImport("kernel32.dll")]
    internal static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern bool QueryFullProcessImageName(IntPtr handle, uint flags, StringBuilder name, ref int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    internal static extern int GetPackageFamilyName(IntPtr handle, ref int size, StringBuilder name);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern IntPtr GetThreadDesktop(uint id);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetUserObjectInformation(IntPtr obj, int index, StringBuilder name, int size, out int bytes);

    internal static string DesktopName()
    {
        const int NameIndex = 2;
        var name = new StringBuilder(256);
        int needed;
        IntPtr desktop = GetThreadDesktop(GetCurrentThreadId());
        return GetUserObjectInformation(desktop, NameIndex, name, name.Capacity * 2, out needed)
            ? name.ToString() : "Unknown";
    }
}
