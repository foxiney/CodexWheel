using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Generate the app and tray icon without external fonts or image assets.
internal static class BuildIcon
{
    static void Main()
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
        using (var file = new BinaryWriter(File.Create(@"assets\CodexWheel.ico")))
        {
            file.Write((ushort)0);
            file.Write((ushort)1);
            file.Write((ushort)sizes.Length);
            int offset = 6 + sizes.Length * 16;
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                byte[] image = Draw(n);
                file.BaseStream.Position = 6 + i * 16;
                file.Write(unchecked((byte)n));
                file.Write(unchecked((byte)n));
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)32);
                file.Write(image.Length);
                file.Write(offset);
                file.BaseStream.Position = offset;
                file.Write(image);
                offset += image.Length;
            }
        }
    }

    static byte[] Draw(int n)
    {
        using (var bitmap = new Bitmap(n, n, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bitmap))
        using (var fill = new LinearGradientBrush(new Point(0, 0), new Point(32, 32),
            Color.FromArgb(0, 159, 133), Color.FromArgb(0, 75, 85)))
        using (var pen = new Pen(Color.White, 2.65F))
        using (var plus = new Pen(Color.White, 1.85F))
        using (var shape = new GraphicsPath())
        using (var data = new MemoryStream())
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(n / 32F, n / 32F);
            shape.AddArc(0, 0, 16, 16, 180, 90);
            shape.AddArc(16, 0, 16, 16, 270, 90);
            shape.AddArc(16, 16, 16, 16, 0, 90);
            shape.AddArc(0, 16, 16, 16, 90, 90);
            shape.CloseFigure();
            g.FillPath(fill, shape);
            pen.StartCap = pen.EndCap = plus.StartCap = plus.EndCap = LineCap.Round;
            g.DrawEllipse(pen, 6, 6, 16, 16);
            g.DrawLine(pen, 20, 20, 26, 26);
            g.DrawLine(plus, 10.5F, 14, 17.5F, 14);
            g.DrawLine(plus, 14, 10.5F, 14, 17.5F);
            g.Flush();
            // Small icons use a 32-bit DIB so .NET Framework can load each size.
            if (n == 256) bitmap.Save(data, ImageFormat.Png);
            else
            {
                var writer = new BinaryWriter(data);
                writer.Write(40);
                writer.Write(n);
                writer.Write(n * 2);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(new byte[24]);
                for (int y = n - 1; y >= 0; y--)
                    for (int x = 0; x < n; x++) writer.Write(bitmap.GetPixel(x, y).ToArgb());
                writer.Write(new byte[((n + 31) / 32) * 4 * n]);
            }
            return data.ToArray();
        }
    }
}
