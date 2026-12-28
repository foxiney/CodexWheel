using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

// Offscreen rendering of the real controls. No tray, mouse hook or settings file.
internal static class RenderPanels
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var icon = new Icon(@"assets\CodexWheel.ico", 48, 48))
        {
            foreach (bool chinese in new[] { true, false })
            using (var panel = new ZoomView(new Settings(), chinese, icon))
            {
                using (var graphics = Graphics.FromHwnd(IntPtr.Zero))
                    panel.Scale(new SizeF(graphics.DpiX / 96F, graphics.DpiY / 96F));
                panel.Display(false, 0, false, true, true);
                panel.CreateControl();
                using (var bitmap = new Bitmap(panel.Width, panel.Height))
                {
                    panel.DrawToBitmap(bitmap, panel.ClientRectangle);
                    bitmap.Save(Path.Combine("docs", chinese ? "panel-zh.png" : "panel-en.png"), ImageFormat.Png);
                }
            }
        }
    }
}
