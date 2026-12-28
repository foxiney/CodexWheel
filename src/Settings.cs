using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

// Only these three preferences are saved. Pausing lasts until the process exits.
internal sealed class Settings
{
    internal int Notches = 1;
    internal bool Reverse;
    internal bool Numpad;

    internal static string DefaultFile
    {
        get
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return String.IsNullOrEmpty(root) ? null : Path.Combine(root, "CodexWheel", "settings.ini");
        }
    }

    internal static Settings Parse(string text)
    {
        var result = new Settings();
        using (var lines = new StringReader(text ?? ""))
        {
            string line;
            while ((line = lines.ReadLine()) != null)
            {
                int split = line.IndexOf('=');
                if (split <= 0) continue;
                string key = line.Substring(0, split).Trim().ToLowerInvariant();
                string value = line.Substring(split + 1).Trim();
                bool flag;
                int count;
                if (key == "notches" && Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out count)
                    && count >= 1 && count <= 3) result.Notches = count;
                if (key == "reverse" && Boolean.TryParse(value, out flag)) result.Reverse = flag;
                if (key == "numpad" && Boolean.TryParse(value, out flag)) result.Numpad = flag;
            }
        }
        return result;
    }

    internal static Settings Load(string path, out bool readable)
    {
        readable = true;
        if (!String.IsNullOrEmpty(path))
        {
            try
            {
                using (var file = File.OpenRead(path))
                {
                    if (file.Length <= 4096)
                        using (var reader = new StreamReader(file)) return Parse(reader.ReadToEnd());
                }
            }
            catch (FileNotFoundException) { return new Settings(); }
            catch (DirectoryNotFoundException) { return new Settings(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
        }
        readable = false;
        return new Settings();
    }

    internal bool Save(string path)
    {
        if (String.IsNullOrEmpty(path)) return false;
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string text = String.Format(CultureInfo.InvariantCulture,
                "notches={0}\r\nreverse={1}\r\nnumpad={2}\r\n", Notches, Reverse, Numpad);
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            return true;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (SecurityException) { }
        try { File.Delete(temp); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (SecurityException) { }
        return false;
    }
}
