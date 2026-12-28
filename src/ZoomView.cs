using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// All dimensions below are 96-DPI logical pixels. The parent form handles DPI scaling.
internal sealed class ZoomView : UserControl
{
    internal static readonly Color Accent = Color.FromArgb(0, 105, 87);
    internal static readonly Color Ink = Color.FromArgb(22, 42, 48);
    internal static readonly Color Muted = Color.FromArgb(76, 97, 105);
    static readonly Color Border = Color.FromArgb(210, 222, 222);
    static readonly Color Warm = Color.FromArgb(149, 76, 0);
    readonly bool zh;
    readonly Settings settings;
    readonly Label status, hint;
    readonly Label[] guides = new Label[2];
    readonly CheckBox reverse, numpad;
    readonly Font titleFont, detailFont, strongFont, guideFont;
    internal readonly Button HideButton, PauseButton, ExitButton;
    internal event EventHandler Changed;

    internal ZoomView(Settings preferences, bool chinese, Icon icon)
    {
        zh = chinese;
        settings = preferences;
        AutoScaleMode = AutoScaleMode.Inherit;
        SuspendLayout();
        Size = new Size(452, 430);
        Font = new Font(zh ? "Microsoft YaHei UI" : "Segoe UI", 10F);
        titleFont = new Font("Segoe UI", 16F, FontStyle.Bold);
        detailFont = new Font(Font.FontFamily, 9F);
        strongFont = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        guideFont = new Font(Font.FontFamily, 10.25F, FontStyle.Bold);
        BackColor = Color.White;
        ForeColor = Ink;
        DoubleBuffered = true;
        TabStop = false;

        var logo = new Bitmap(icon.Width, icon.Height);
        using (var graphics = Graphics.FromImage(logo)) graphics.DrawIcon(icon, 0, 0);
        var mark = new PictureBox { Location = new Point(22, 20), Size = new Size(38, 38),
            SizeMode = PictureBoxSizeMode.Zoom, Image = logo, TabStop = false };
        Controls.Add(mark);
        TextLine("CodexWheel", 71, 13, 159, 40, titleFont, Ink);
        TextLine("v" + Application.ProductVersion, 230, 17, 88, 36, detailFont, Muted);
        status = TextLine("", 332, 23, 98, 29, strongFont, Accent);
        status.TextAlign = ContentAlignment.MiddleCenter;
        hint = TextLine("", 21, 64, 413, 24, detailFont, Muted);

        // A live reference changes with the user's choice of wheel direction.
        Panel guide = new Panel { Location = new Point(22, 101), Size = new Size(408, 87),
            BackColor = Color.FromArgb(237, 248, 245) };
        Controls.Add(guide);
        for (int i = 0; i < 3; ++i)
        {
            Label keys = new Label { Text = new[] { T("Ctrl + 滚轮 ↑", "Ctrl + Wheel ↑"), T("Ctrl + 滚轮 ↓", "Ctrl + Wheel ↓"), "Ctrl + 0" }[i],
                Location = new Point(136 * i, 12), Size = new Size(136, 28), Font = guideFont,
                ForeColor = Accent, TextAlign = ContentAlignment.MiddleCenter };
            keys.AccessibleName = i == 2 ? "Ctrl + 0" : (i == 0 ?
                T("Ctrl 加滚轮向上", "Ctrl + wheel up") : T("Ctrl 加滚轮向下", "Ctrl + wheel down"));
            guide.Controls.Add(keys);
            Label caption = new Label { Location = new Point(136 * i, 41), Size = new Size(136, 30),
                TextAlign = ContentAlignment.MiddleCenter };
            if (i == 2) caption.Text = T("恢复默认", "Reset");
            else guides[i] = caption;
            guide.Controls.Add(caption);
            if (i != 0)
                guide.Controls.Add(new Panel { BackColor = Border, Bounds = new Rectangle(136 * i, 21, 1, 44) });
        }

        TextLine(T("每级缩放所需格数", "Notches per zoom step"), 21, 204, 216, 38, Font, Ink);
        Panel steps = new Panel { Bounds = new Rectangle(245, 205, 187, 37),
            AccessibleName = T("滚轮格数", "Wheel notches") };
        Controls.Add(steps);
        for (int i = 1; i <= 3; i++)
        {
            var option = new RadioButton { Appearance = Appearance.Button, FlatStyle = FlatStyle.Flat,
                Text = i.ToString() + (zh ? " 格" : ""), TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle((i-1) * 63, 0, 59, 36), TabIndex = i, Cursor = Cursors.Hand,
                Checked = settings.Notches == i, Tag = i };
            option.FlatAppearance.CheckedBackColor = Accent;
            StyleOption(option);
            option.CheckedChanged += delegate(object sender, EventArgs args) {
                var selected = (RadioButton)sender;
                StyleOption(selected);
                if (selected.Checked) { settings.Notches = (int)selected.Tag; NotifyChange(); }
            };
            steps.Controls.Add(option);
        }

        reverse = Toggle(T("反转滚轮方向", "Reverse wheel direction"), settings.Reverse, 255);
        numpad = Toggle(T("使用小键盘的加减键", "Use numpad + and − shortcuts"), settings.Numpad, 297);
        reverse.CheckedChanged += delegate { settings.Reverse = reverse.Checked; NotifyChange(); };
        numpad.CheckedChanged += delegate { settings.Numpad = numpad.Checked; NotifyChange(); };
        TextLine(T("如果默认快捷键无效，可以尝试小键盘模式。", "Try numpad mode if the default shortcuts do not work."),
            21, 330, 413, 24, detailFont, Muted);
        Controls.Add(new Panel { Bounds = new Rectangle(22, 366, 408, 1), BackColor = Border });
        ExitButton = ActionButton(T("退出", "Exit"), 22, 76, false);
        ExitButton.FlatAppearance.BorderSize = 0;
        ExitButton.ForeColor = Muted;
        PauseButton = ActionButton("", 186, 94, false);
        HideButton = ActionButton(T("收起到托盘", "Hide to tray"), 291, 139, true);
        UpdateGuide();
        ResumeLayout(false);
    }

    string T(string cn, string en) { return zh ? cn : en; }

    static void StyleOption(RadioButton option)
    {
        option.FlatAppearance.BorderColor = option.Checked ? Accent : Border;
        option.BackColor = option.Checked ? Accent : Color.White;
        option.ForeColor = option.Checked ? Color.White : Ink;
        option.FlatAppearance.MouseOverBackColor = option.Checked ? Accent : Color.FromArgb(239, 245, 244);
    }

    Label TextLine(string text, int x, int y, int w, int h, Font font, Color color)
    {
        var line = new Label { Text = text, Bounds = new Rectangle(x, y, w, h), Font = font,
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = color, UseMnemonic = false };
        Controls.Add(line);
        return line;
    }

    CheckBox Toggle(string text, bool value, int y)
    {
        var box = new ToggleSwitch { Text = text, Checked = value, AccessibleName = text,
            Bounds = new Rectangle(22, y, 408, 38), Cursor = Cursors.Hand };
        Controls.Add(box);
        return box;
    }

    Button ActionButton(string text, int x, int width, bool primary)
    {
        var button = new Button { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            Bounds = new Rectangle(x, 381, width, 36), BackColor = primary ? Accent : Color.White,
            ForeColor = primary ? Color.White : Ink };
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(0, 86, 73) : Color.FromArgb(239, 245, 244);
        Controls.Add(button);
        return button;
    }

    void UpdateGuide()
    {
        guides[settings.Reverse ? 1 : 0].Text = T("放大", "Zoom in");
        guides[settings.Reverse ? 0 : 1].Text = T("缩小", "Zoom out");
    }

    void NotifyChange()
    {
        UpdateGuide();
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    internal void Display(bool paused, int error, bool listening, bool available, bool fileOk)
    {
        string text = paused ? T("已暂停", "Paused") :
            error != 0 ? T("监听失败", "Error") : T("已启用", "Enabled");
        Color ink = paused || error != 0 ? Warm : Accent;
        Color fill = paused || error != 0 ? Color.FromArgb(255, 244, 226) : Color.FromArgb(220, 246, 234);
        status.Text = text;
        status.ForeColor = ink;
        status.BackColor = fill;
        PauseButton.Text = paused ? T("继续", "Resume") : T("暂停", "Pause");
        hint.ForeColor = fileOk && error == 0 ? Muted : Warm;
        hint.Text = !fileOk ? T("无法读写设置。本次更改可能无法保存。", "Settings unavailable. Changes may not be saved.") :
            paused ? T("已暂停滚轮缩放，点击「继续」重新启用。", "Wheel zoom is paused. Select Resume to enable it.") :
            error != 0 ? T("切回 Codex 窗口重试。系统错误码 ", "Refocus Codex to retry. System error ") + error :
            listening ? T("Codex 正在前台。按住 Ctrl 并滚动鼠标即可缩放。", "Codex is active. Hold Ctrl and scroll to zoom.") :
            available ? T("已识别 Codex。点击对话区，按住 Ctrl 并滚动鼠标。", "Click the Codex chat, hold Ctrl and scroll to zoom.") :
            T("等待 Codex 桌面窗口。打开应用后即可使用。", "Waiting for the Codex desktop window.");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (Control control in Controls)
            {
                var box = control as PictureBox;
                if (box != null && box.Image != null) { box.Image.Dispose(); box.Image = null; }
            }
            titleFont.Dispose();
            detailFont.Dispose();
            strongFont.Dispose();
            guideFont.Dispose();
        }
        base.Dispose(disposing);
    }

    // Keep the native checkbox's accessibility, tab order and Space-key behavior.
    sealed class ToggleSwitch : CheckBox
    {
        internal ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int h = (int)Math.Round(Height * 0.55);
            int w = h * 2;
            int x = Width - w - 1, y = (Height - h) / 2;
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, x - 3, Height), Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = new GraphicsPath())
            using (var track = new SolidBrush(Checked ? Accent : Color.FromArgb(121, 138, 145)))
            {
                shape.AddArc(x, y, h, h, 90, 180);
                shape.AddArc(x + w - h, y, h, h, 270, 180);
                shape.CloseFigure();
                e.Graphics.FillPath(track, shape);
                int pad = Math.Max(2, h / 7);
                e.Graphics.FillEllipse(Brushes.White, x + pad + (Checked ? w - h : 0), y + pad, h - pad * 2, h - pad * 2);
            }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
        }
    }
}
