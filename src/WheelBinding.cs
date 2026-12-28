using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

// Construct, use and dispose on the UI thread. Both hooks run on that
// thread, and both delegates stay rooted for the life of the registration.
internal sealed class WheelBinding : IDisposable
{
    private static readonly int InputSize = Marshal.SizeOf(typeof(Native.Input));
    private readonly Native.FocusProc focusCallback;
    private readonly Native.MouseProc mouseCallback;
    private WheelSteps steps;
    private ZoomKeys keys;
    private IntPtr focusHook, mouseHook, target;
    private uint targetPid;
    private bool disposed;

    internal event EventHandler StateChanged;
    internal bool Paused { get; private set; }
    internal bool Listening { get { return target != IntPtr.Zero && mouseHook != IntPtr.Zero; } }
    internal int HookError { get; private set; }

    internal WheelBinding()
    {
        Configure(1, false, false);
        focusCallback = delegate
        {
            if (!Paused && !disposed) RefreshFocus();
        };
        mouseCallback = OnMouse;
        focusHook = Native.SetWinEventHook(Native.Foreground, Native.Foreground,
            IntPtr.Zero, focusCallback, 0, 0, 0);
        if (focusHook == IntPtr.Zero) throw new Win32Exception(LastError());
        RefreshFocus();
    }

    internal void Configure(int notches, bool reverse, bool numpad)
    {
        steps = new WheelSteps(notches, reverse);
        keys = new ZoomKeys(numpad, CanSend, SendKeys);
    }

    internal void SetPaused(bool value)
    {
        if (disposed || Paused == value) return;
        Paused = value;
        RefreshFocus(true);
    }

    internal void RefreshFocus() { RefreshFocus(false); }

    private void RefreshFocus(bool forceNotification)
    {
        if (disposed) return;
        IntPtr oldTarget = target;
        int oldError = HookError;
        try
        {
            if (StopListening() && !Paused)
            {
                IntPtr current = Native.GetForegroundWindow();
                uint pid;
                if (Target.Matches(current, out pid) && current == Native.GetForegroundWindow())
                {
                    mouseHook = Native.SetWindowsHookEx(Native.LowLevelMouse, mouseCallback,
                        Native.GetModuleHandle(null), 0);
                    if (mouseHook == IntPtr.Zero) HookError = LastError();
                    else
                    {
                        targetPid = pid;
                        target = current;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Let input through if a foreground notification cannot be processed.
            target = IntPtr.Zero;
            HookError = Native.GeneralFailure;
        }

        if (!forceNotification && oldTarget == target && oldError == HookError) return;
        EventHandler changed = StateChanged;
        if (changed != null) changed(this, EventArgs.Empty);
    }

    private static int LastError()
    {
        int error = Marshal.GetLastWin32Error();
        return error == 0 ? Native.GeneralFailure : error;
    }

    private bool StopListening()
    {
        target = IntPtr.Zero;
        targetPid = 0;
        HookError = 0;
        steps.Reset();
        if (mouseHook == IntPtr.Zero) return true;
        if (!Native.UnhookWindowsHookEx(mouseHook))
        {
            int error = LastError();
            // Windows can already have removed a timed-out hook. For any
            // other failure retain the handle and avoid a second registration.
            if (error != Native.InvalidHook)
            {
                HookError = error;
                return false;
            }
        }
        mouseHook = IntPtr.Zero;
        return true;
    }

    private static bool Held(int vk) { return Native.GetAsyncKeyState(vk) < 0; }

    private bool CanSend() { return Eligible(0); }

    private bool Eligible(uint flags)
    {
        if (!Listening || Paused || !Held(Native.Ctrl)) return false;
        bool other = Held(Native.Shift) || Held(Native.Alt) || Held(Native.LeftWin) || Held(Native.RightWin);
        uint pid;
        bool current = Native.GetForegroundWindow() == target &&
            Native.GetWindowThreadProcessId(target, out pid) != 0 && pid == targetPid;
        return WheelSteps.Eligible(true, other, current, flags);
    }

    private static uint SendKeys(Native.Input[] inputs)
    {
        return Native.SendInput((uint)inputs.Length, inputs, InputSize);
    }

    private bool MapWheel(Native.MouseEvent ev)
    {
        int delta = WheelSteps.Delta(ev.data);
        if (delta == 0 || !Eligible(ev.flags) ||
            Native.GetAncestor(Native.WindowFromPoint(ev.pt), Native.Root) != target)
        {
            steps.Reset();
            return false;
        }
        int count = steps.Take(delta, ev.time);
        if (count == 0 || keys.Send(count)) return true;
        steps.Reset();
        return false;
    }

    private IntPtr OnMouse(int code, IntPtr message, IntPtr param)
    {
        // No title reads, UI callbacks, process opens or I/O on this path.
        if (code == 0 && message == (IntPtr)Native.Wheel)
        {
            try
            {
                if (MapWheel(Marshal.PtrToStructure<Native.MouseEvent>(param))) return (IntPtr)1;
            }
            catch (Exception) { steps.Reset(); }
        }
        return Native.CallNextHookEx(mouseHook, code, message, param);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (focusHook != IntPtr.Zero) Native.UnhookWinEvent(focusHook);
        focusHook = IntPtr.Zero;
        StopListening();
    }
}

// Ctrl remains under the user's control. Only send the zoom key down and up.
// Injected dependencies keep the delivery and recovery paths testable offline.
internal sealed class ZoomKeys
{
    private readonly Native.Input[] increase, decrease;
    private readonly Func<bool> ready;
    private readonly Func<Native.Input[], uint> send;

    internal ZoomKeys(bool numpad, Func<bool> ready, Func<Native.Input[], uint> send)
    {
        this.ready = ready;
        this.send = send;
        increase = KeyPair(numpad ? Native.Add : Native.Plus);
        decrease = KeyPair(numpad ? Native.Subtract : Native.Minus);
    }

    internal static Native.Input[] KeyPair(ushort vk)
    {
        var pair = new Native.Input[2];
        pair[0].type = Native.Keyboard;
        pair[0].payload.keyboard.key = vk;
        pair[1] = pair[0];
        pair[1].payload.keyboard.flags = Native.KeyUp;
        return pair;
    }

    internal bool Send(int count)
    {
        Native.Input[] pair = count > 0 ? increase : decrease;
        for (int i = 0; i < Math.Abs(count); i++)
        {
            // Recheck focus and modifiers between steps of a coalesced message.
            // Pass through only if no zoom key has already been delivered.
            if (!ready()) return i > 0;
            uint sent = send(pair);
            if (sent == 0) return i > 0;
            if (sent == 1)
            {
                send(new[] { pair[1] });
                return true;
            }
        }
        return count != 0;
    }
}
