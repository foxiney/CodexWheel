using System;
using System.Runtime.InteropServices;

// No hooks, native windows or keyboard input. ZoomKeys writes into test doubles.
internal static class WheelTests
{
    static int total, failures;
    static void Check(bool ok, string label)
    {
        ++total;
        if (ok) return;
        ++failures;
        Console.Error.WriteLine("FAIL " + label);
    }

    static void TestTarget()
    {
        const string package = "OpenAI.Codex_2p2nqsd0c76g0";
        const string app = @"C:\Program Files\WindowsApps\OpenAI.Codex_26.1218.6710.0_x64__2p2nqsd0c76g0\app\";
        foreach (string name in new string[] { "Codex.exe", "ChatGPT.exe" })
        {
            string path = app + name;
            Check(Target.IsCodex(path, package), "installed " + name);
            Check(Target.IsCodex(path.ToUpperInvariant(), package.ToLowerInvariant()), "case " + name);
            Check(Target.IsCodex(path, null), "no family " + name);
            Check(Target.IsCodex(path, ""), "empty family " + name);
            Check(Target.IsCodex(path.Replace("26.1218.6710.0_x64", "27.11.12.0_arm64"), null), "version update " + name);
            Check(Target.IsCodex(path.Replace(@"C:\Program Files", "D:"), null), "secondary drive " + name);
            Check(!Target.IsCodex(path.Replace("Program Files", "Downloads"), null), "imitated install " + name);
            Check(!Target.IsCodex(path.Replace("26.1218.6710.0", "preview"), null), "malformed version " + name);
            Check(!Target.IsCodex(path.Replace("_x64__", "_x64__hijack__"), null), "unexpected suffix " + name);
            Check(!Target.IsCodex(path, "OpenAI.ChatGPT_2p2nqsd0c76g0"), "different family " + name);
            Check(!Target.IsCodex(path.Replace("2p2nqsd0c76g0", "abc"), null), "other publisher " + name);
            Check(!Target.IsCodex(path.Replace("WindowsApps", "Temp"), null), "not WindowsApps " + name);
            Check(!Target.IsCodex(path.Replace("OpenAI.Codex_", "OpenAI.ChatGPT_"), null), "unrelated package " + name);
            Check(!Target.IsCodex(@"C:\Tools\" + name, null), "unrelated path " + name);
            Check(!Target.IsCodex(path + ".bak", package), "wrong suffix " + name);
        }
        Check(!Target.IsCodex(app + "chrome_proxy.exe", package), "different executable");
        Check(!Target.IsCodex(app + @"resources\codex.exe", null), "CLI path without family");
        Check(!Target.IsCodex(null, null), "missing path");
        Check(!Target.IsCodex("", null), "empty path");
        Check(!Target.IsCodex(app + @"resources\codex.exe", package), "CLI with same family");
        Check(Target.IsAppClass("Chrome_WidgetWin_1"), "desktop class");
        Check(Target.IsAppClass("Chrome_WidgetWin_10"), "multi-digit class");
        foreach (string cls in new[] { null, "", "Chrome_WidgetWin_", "Chrome_WidgetWin_X",
            "Chrome_WidgetWin_1extra", "Chrome_RenderWidgetHostHWND", "ConsoleWindowClass", "Codex" })
            Check(!Target.IsAppClass(cls), "excluded class " + cls);
    }

    static void TestModifiers()
    {
        for (int mask = 0; mask < 8; ++mask)
        {
            foreach (uint flags in new uint[] { 0, 1, 2, 3 })
            {
                bool expected = mask == 5 && flags == 0;
                bool actual = WheelSteps.Eligible((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, flags);
                Check(expected == actual, "modifiers, window and flags " + mask + "/" + flags);
            }
        }
    }

    static void TestDeltas()
    {
        foreach (int delta in new int[] { -32768, -600, -120, -1, 0, 1, 30, 120, 480, 32767 })
            Check(WheelSteps.Delta(unchecked(((uint)delta << 16) | 0xABC0u)) == delta, "signed delta " + delta);
        foreach (int sign in new int[] { 1, -1 })
        {
            WheelSteps w = new WheelSteps();
            Check(w.Take(sign * 120, 20) == sign, "single " + sign);
            Check(w.Take(sign * 360, 30) == 3 * sign, "multiple " + sign);
            Check(w.Take(sign * 30, 40) == 0 && w.Take(sign * 30, 45) == 0 &&
                w.Take(sign * 30, 50) == 0 && w.Take(sign * 30, 55) == sign, "fine " + sign);
            Check(w.Take(sign * 185, 60) == sign && w.Take(sign * 55, 70) == sign, "remainder " + sign);
            Check(w.Take(sign * 60, 80) == 0 && w.Take(-sign * 60, 90) == 0 &&
                w.Take(-sign * 60, 95) == -sign, "reverse " + sign);
            Check(w.Take(sign * 60, 100) == 0 && w.Take(sign * 60, 550) == sign, "timeout boundary " + sign);
            Check(w.Take(sign * 60, 600) == 0 && w.Take(sign * 60, 1051) == 0, "timeout " + sign);
            w.Reset();
            Check(w.Take(sign * 60, 1060) == 0, "explicit reset " + sign);
            Check(w.Take(sign * 60, uint.MaxValue - 20) == 0 && w.Take(sign * 60, 20) == sign, "clock wrap " + sign);
        }
    }

    static void TestPreferences()
    {
        foreach (int invalid in new[] { Int32.MinValue, -1, 0, 4, Int32.MaxValue })
        {
            bool rejected = false;
            try { new WheelSteps(invalid); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "invalid sensitivity " + invalid);
        }
        foreach (int notches in new[] { 1, 2, 3 })
        foreach (bool reverse in new[] { false, true })
        foreach (int sign in new[] { -1, 1 })
        {
            var steps = new WheelSteps(notches, reverse);
            int expected = reverse ? -sign : sign;
            string info = String.Format(" ({0}, reverse={1}, sign={2})", notches, reverse, sign);
            int actual = 0;
            for (uint i = 1; i <= notches; i++)
            {
                actual = steps.Take(sign * 120, i * 350);
                if (i < notches) Check(actual == 0, "partial step" + info);
            }
            Check(actual == expected, "notch count" + info);
            Check(steps.Take(sign * 240 * notches, 1100) == 2 * expected, "coalesced" + info);
            Check(steps.Take(sign * 32767, 1150) == 4 * expected, "limit burst" + info);
            Check(steps.Take(sign * 10, 1200) == 0, "no excess after burst" + info);
            int remaining = sign * (120 * notches - 10);
            Check(steps.Take(remaining, 1201) == expected, "sub-notch remainder" + info);
        }
        var slow = new WheelSteps(2);
        Check(slow.Take(120, 0) == 0 && slow.Take(120, 800) == 1, "multi-notch gap inclusive");
        Check(slow.Take(120, 900) == 0 && slow.Take(120, 1701) == 0, "multi-notch gap reset");
    }

    static void TestDelivery()
    {
        foreach (bool numpad in new[] { false, true })
        foreach (int sign in new[] { -1, 1 })
        {
            ushort expected = numpad
                ? (sign > 0 ? Native.Add : Native.Subtract)
                : (sign > 0 ? Native.Plus : Native.Minus);
            int attempts = 0;
            bool ready = true;
            var normal = new ZoomKeys(numpad, () => ready, pair =>
            {
                attempts++;
                Check(pair.Length == 2 && pair[0].payload.keyboard.key == expected &&
                    pair[1].payload.keyboard.key == expected, "mapped key " + expected);
                return 2;
            });
            Check(!normal.Send(0) && attempts == 0, "no movement");
            Check(normal.Send(3 * sign) && attempts == 3, "three complete steps");
            ready = false;
            Check(!normal.Send(sign) && attempts == 3, "focus lost before delivery");

            attempts = 0;
            var lostFocus = new ZoomKeys(numpad, () => attempts == 0, pair =>
            {
                attempts++;
                return 2;
            });
            Check(lostFocus.Send(3 * sign) && attempts == 1, "focus lost after one step");

            attempts = 0;
            var partial = new ZoomKeys(numpad, () => true, pair =>
            {
                if (++attempts == 1) return 1;
                Check(pair.Length == 1 && pair[0].payload.keyboard.key == expected &&
                    pair[0].payload.keyboard.flags == Native.KeyUp, "retry key up only");
                return 1;
            });
            Check(partial.Send(2 * sign) && attempts == 2, "partial input recovered");
        }

        var blocked = new ZoomKeys(false, () => true, pair => 0);
        Check(!blocked.Send(1), "blocked shortcut passes through");
        int sent = 0;
        var interrupted = new ZoomKeys(false, () => true, pair => ++sent == 1 ? 2u : 0u);
        Check(interrupted.Send(-3) && sent == 2, "no duplicate after successful first step");
    }

    static void TestLayout()
    {
        bool x64 = IntPtr.Size == 8;
        Check(Marshal.SizeOf(typeof(Native.Input)) == (x64 ? 40 : 28), "INPUT size");
        Check(Marshal.OffsetOf(typeof(Native.Input), "payload").ToInt32() == (x64 ? 8 : 4), "INPUT union offset");
        Check(Marshal.SizeOf(typeof(Native.KeyInput)) == (x64 ? 24 : 16), "KEYBDINPUT size");
        Check(Marshal.OffsetOf(typeof(Native.KeyInput), "flags").ToInt32() == 4, "KEYBDINPUT flags");
        Check(Marshal.OffsetOf(typeof(Native.KeyInput), "extra").ToInt32() == (x64 ? 16 : 12), "KEYBDINPUT extra");
        Check(Marshal.SizeOf(typeof(Native.MouseEvent)) == (x64 ? 32 : 24), "MSLLHOOKSTRUCT size");
        Check(Marshal.OffsetOf(typeof(Native.MouseEvent), "data").ToInt32() == 8, "MSLLHOOKSTRUCT data");
        Check(Marshal.OffsetOf(typeof(Native.MouseEvent), "flags").ToInt32() == 12, "MSLLHOOKSTRUCT flags");
        Check(Native.Plus == 0xbb && Native.Minus == 0xbd, "OEM shortcuts");
        Check(Native.Add == 0x6b && Native.Subtract == 0x6d, "numpad shortcuts");
        foreach (ushort vk in new ushort[] { Native.Plus, Native.Minus, Native.Add, Native.Subtract })
        {
            Native.Input[] pair = ZoomKeys.KeyPair(vk);
            Check(pair.Length == 2, "one pair");
            for (int i=0; i<2; ++i)
            {
                Native.KeyInput key = pair[i].payload.keyboard;
                Check(pair[i].type == 1 && key.key == vk, "keyboard type and key " + i);
                Check(key.flags == (uint)(i * 2), "down/up " + i);
                Check(key.scan == 0 && key.time == 0 && key.extra == UIntPtr.Zero, "no extra fields " + i);
            }
        }
    }

    public static int Main()
    {
        TestTarget();
        TestModifiers();
        TestDeltas();
        TestPreferences();
        TestLayout();
        TestDelivery();
        SettingsTests.Run();
        Console.WriteLine("{0}/{1} wheel checks passed ({2}-bit).", total - failures, total, 8 * IntPtr.Size);
        return failures == 0 ? 0 : 1;
    }
}
