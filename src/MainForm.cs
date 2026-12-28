using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class MainForm : Form
{
    readonly WheelBinding binding;
    readonly Settings settings;
    readonly bool zh;
    readonly ZoomView view;
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu;
    readonly ToolStripMenuItem pauseItem;
    readonly Icon appIcon;
    bool exiting, fileOk, refreshQueued;
    int lastError;

    internal MainForm(WheelBinding service, bool chinese)
    {
        binding = service;
        zh = chinese;
        settings = Settings.Load(Settings.DefaultFile, out fileOk);
        binding.Configure(settings.Notches, settings.Reverse, settings.Numpad);
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Text = zh ? "CodexWheel · 滚轮缩放" : "CodexWheel";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon = appIcon;
        view = new ZoomView(settings, zh, appIcon);
        ClientSize = view.Size;
        Controls.Add(view);
        view.Dock = DockStyle.Fill;
        view.Changed += OnSettingsChanged;
        view.HideButton.Click += delegate { Hide(); };
        view.PauseButton.Click += Toggle;
        view.ExitButton.Click += Quit;
        CancelButton = view.HideButton;
        AcceptButton = view.HideButton;

        menu = new ContextMenuStrip();
        menu.Items.Add(zh ? "打开 CodexWheel" : "Open CodexWheel", null, delegate { Restore(); });
        pauseItem = (ToolStripMenuItem)menu.Items.Add("", null, Toggle);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(zh ? "退出" : "Exit", null, Quit);
        tray = new NotifyIcon { Icon = appIcon, ContextMenuStrip = menu };
        tray.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) Restore();
        };
        tray.Visible = true;
        binding.StateChanged += QueueRefresh;
        ResumeLayout(true);
        RefreshStatus();
    }

    void OnSettingsChanged(object sender, EventArgs args)
    {
        binding.Configure(settings.Notches, settings.Reverse, settings.Numpad);
        fileOk = settings.Save(Settings.DefaultFile);
        RefreshStatus();
    }

    // Keep process enumeration, drawing and shell calls outside the hook stack.
    void QueueRefresh(object sender, EventArgs args)
    {
        if (refreshQueued || exiting || !IsHandleCreated || IsDisposed) return;
        refreshQueued = true;
        BeginInvoke(new MethodInvoker(delegate {
            refreshQueued = false;
            if (!exiting && !IsDisposed) RefreshStatus();
        }));
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && view != null) RefreshStatus();
    }

    void RefreshStatus()
    {
        bool paused = binding.Paused;
        int error = binding.HookError;
        pauseItem.Text = paused ? (zh ? "继续" : "Resume") : (zh ? "暂停" : "Pause");
        string state = paused ? (zh ? "已暂停" : "Paused") :
            error != 0 ? (zh ? "监听失败" : "Hook error") :
            binding.Listening ? (zh ? "缩放已就绪" : "Ready to zoom") : (zh ? "已启用" : "Enabled");
        tray.Text = "CodexWheel · " + state;
        if (error != 0 && lastError != error && !Visible)
            tray.ShowBalloonTip(4000, "CodexWheel", state + " (" + error + ")", ToolTipIcon.Warning);
        lastError = error;
        if (Visible)
            view.Display(paused, error, binding.Listening, !paused && !binding.Listening && Target.IsOpen(), fileOk);
    }

    internal void Restore()
    {
        if (exiting || IsDisposed) return;
        Show();
        Activate();
        RefreshStatus();
    }

    void Toggle(object sender, EventArgs args)
    {
        binding.SetPaused(!binding.Paused);
    }

    void Quit(object sender, EventArgs args)
    {
        exiting = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        else exiting = true;
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            binding.StateChanged -= QueueRefresh;
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            if (menu != null) menu.Dispose();
            if (appIcon != null) appIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
