using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("CodexWheel")]
[assembly: AssemblyProduct("CodexWheel")]
[assembly: AssemblyDescription("Ctrl + mouse wheel zoom for the Codex desktop app on Windows")]
[assembly: AssemblyCopyright("Copyright © 2026 CodexWheel contributors")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyInformationalVersion("1.1.0")]

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        bool zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        bool trayOnly = args.Length == 1 && String.Equals(args[0], "--tray", StringComparison.OrdinalIgnoreCase);
        if (args.Length > 0 && !trayOnly)
        {
            MessageBox.Show(zh ? "用法：CodexWheel.exe [--tray]" : "Usage: CodexWheel.exe [--tray]", "CodexWheel");
            return 2;
        }
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Use the same per-desktop event as v1.0 to avoid a duplicate hook on upgrade.
            string name = @"Local\CodexWheel.373614DA." + Native.DesktopName();
            bool first, firstMarker;
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name, out first))
            using (var marker = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".v11", out firstMarker))
            {
                if (!first)
                {
                    if (!trayOnly) signal.Set();
                    if (firstMarker)
                        MessageBox.Show(zh ? "旧版 CodexWheel 正在运行。请先从托盘退出旧版，再打开新版。"
                                           : "Exit the previous version from the tray, then open CodexWheel again.", "CodexWheel");
                    return 0;
                }
                using (var binding = new WheelBinding())
                using (var panel = new MainForm(binding, zh))
                using (var context = new ApplicationContext())
                {
                    // Supplying MainForm to Application.Run would show it even with --tray.
                    panel.FormClosed += delegate { context.ExitThread(); };
                    IntPtr handle = panel.Handle;
                    var wait = ThreadPool.RegisterWaitForSingleObject(signal, delegate {
                        try { panel.BeginInvoke(new MethodInvoker(panel.Restore)); }
                        catch (InvalidOperationException) { /* Already closing. */ }
                    }, null, Timeout.Infinite, false);
                    try
                    {
                        if (!trayOnly) panel.Show();
                        Application.Run(context);
                    }
                    finally { wait.Unregister(null); }
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show((zh ? "无法运行 CodexWheel。\r\n" : "Could not run CodexWheel.\r\n") +
                ex.Message, "CodexWheel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
