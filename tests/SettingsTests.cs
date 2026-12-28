using System;
using System.IO;

internal static class SettingsTests
{
    static int checks;
    static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException("Settings: " + label);
        checks++;
    }

    internal static void Run()
    {
        string folder = Path.Combine(Path.GetTempPath(), "CodexWheel-test-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(folder, "settings.ini");
        try
        {
            bool readable;
            Settings prefs = Settings.Load(file, out readable);
            Check(readable && prefs.Notches == 1 && !prefs.Reverse && !prefs.Numpad, "defaults");
            Check(!Directory.Exists(folder), "no writes on first launch");
            prefs = Settings.Parse("# header\n  NOTCHES = 2\r\nreverse = TRUE\nnumpad = true\nunused = 0\n");
            Check(prefs.Notches == 2 && prefs.Reverse && prefs.Numpad, "tolerant parser");
            foreach (string value in new[] { "-1", "0", "4", "2.5", "abc", "99999999999999999", "" })
                Check(Settings.Parse("notches=" + value + "\nreverse=x").Notches == 1, "bad value " + value);
            Check(!Settings.Parse("numpad=on\nreverse=null").Numpad, "bad boolean");
            Check(prefs.Save(file), "new file");
            Check(Settings.Load(file, out readable).Reverse && readable, "saved");
            prefs.Reverse = false;
            prefs.Notches = 3;
            Check(prefs.Save(file), "atomic update");
            prefs = Settings.Load(file, out readable);
            Check(readable && prefs.Notches == 3 && !prefs.Reverse && prefs.Numpad, "round trip");
            using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check(!prefs.Save(file), "locked destination");
                Settings.Load(file, out readable);
                Check(!readable, "locked source");
            }
            Check(Directory.GetFiles(folder).Length == 1, "no temp residue");
            File.WriteAllText(file, "notches=2\n" + new string('x', 4096));
            Check(Settings.Load(file, out readable).Notches == 1 && !readable, "oversize");
            Check(!prefs.Save(null), "no available settings directory");
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
            if (Directory.Exists(folder)) Directory.Delete(folder);
        }
        Console.WriteLine("{0} settings checks passed.", checks);
    }
}
