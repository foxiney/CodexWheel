using System;
using System.Text;
using System.Text.RegularExpressions;

internal static class Target
{
    private const string Family = "OpenAI.Codex_2p2nqsd0c76g0";
    private const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
    private const string InstallPath =
        @"\A[A-Z]:\\(?:Program Files\\)?WindowsApps\\OpenAI\.Codex_" +
        @"[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+_(?:x86|x64|arm64|neutral)__2p2nqsd0c76g0\\app\\(?:ChatGPT|Codex)\.exe\z";

    // Match the installed desktop app. Browser tab titles and conversation
    // text play no part in this decision. The CLI lives in app\resources.
    internal static bool IsCodex(string path, string package)
    {
        if (String.IsNullOrEmpty(path) ||
            (!path.EndsWith(@"\app\ChatGPT.exe", IgnoreCase) &&
             !path.EndsWith(@"\app\Codex.exe", IgnoreCase))) return false;

        if (!String.IsNullOrEmpty(package)) return String.Equals(package, Family, IgnoreCase);
        return Regex.IsMatch(path, InstallPath, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    internal static bool IsAppClass(string name)
    {
        const string Prefix = "Chrome_WidgetWin_";
        if (name == null || !name.StartsWith(Prefix, StringComparison.Ordinal) || name.Length == Prefix.Length)
            return false;
        for (int i = Prefix.Length; i < name.Length; i++)
            if (name[i] < '0' || name[i] > '9') return false;
        return true;
    }

    internal static bool Matches(IntPtr window, out uint pid)
    {
        pid = 0;
        if (window == IntPtr.Zero) return false;
        var cls = new StringBuilder(128);
        if (Native.GetClassName(window, cls, cls.Capacity) == 0 || !IsAppClass(cls.ToString()))
            return false;
        if (Native.GetWindowThreadProcessId(window, out pid) == 0) return false;

        IntPtr handle = Native.OpenProcess(Native.QueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero) return false;
        try
        {
            var path = new StringBuilder(2048);
            var family = new StringBuilder(256);
            int size = path.Capacity, n = family.Capacity;
            if (!Native.QueryFullProcessImageName(handle, 0, path, ref size)) return false;

            // A package lookup error must not silently turn a known mismatch
            // into a path-only match. Only Windows' no-package result may do so.
            int result = Native.GetPackageFamilyName(handle, ref n, family);
            if (result == Native.NoPackage) return IsCodex(path.ToString(), null);
            return result == 0 && family.Length > 0 && IsCodex(path.ToString(), family.ToString());
        }
        finally { Native.CloseHandle(handle); }
    }

    internal static bool IsOpen()
    {
        bool found = false;
        Native.EnumWindows(delegate(IntPtr window, IntPtr unused)
        {
            uint pid;
            found = Native.IsWindowVisible(window) && Matches(window, out pid);
            return !found;
        }, IntPtr.Zero);
        return found;
    }
}
