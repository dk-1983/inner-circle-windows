using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class InnerWindow {
    const string Options = @"Software\4vrs\InnerCircle";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "InnerCircle";
    readonly Timer reconnect = new Timer {Interval = 15000};
    NotifyIcon alerts;
    ContextMenuStrip tray;
    bool exiting, background, rememberServer, closeToTray = true;
    bool maximized;
    bool loaded;

    static string StartupCommand(string path) { return "\"" + path + "\" --background"; }

    static bool IsInstalled() {
        return String.Equals(Application.ExecutablePath,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Inner Circle", "InnerCircle.exe"), StringComparison.OrdinalIgnoreCase);
    }

    void PreferenceError() {
        if (alerts != null) alerts.ShowBalloonTip(5000, "Inner Circle",
            Feedback.PreferenceError(ru), ToolTipIcon.Warning);
    }

    ToolStripMenuItem Option(string title, bool startup) {
        var item = new ToolStripMenuItem(title);
        Action refresh = delegate {
            try {
                using (var key = Registry.CurrentUser.OpenSubKey(startup ? RunKey : Options)) {
                    object value = key == null ? null : key.GetValue(startup ? RunName : "CloseToTray");
                    if (startup) item.Checked = StartupCommand(Application.ExecutablePath).Equals(value);
                    else item.Checked = closeToTray = !Object.Equals(value, 0);
                }
            } catch (Exception) { item.Enabled = false; PreferenceError(); }
        };
        refresh();
        tray.Opening += delegate { refresh(); };
        item.Click += delegate {
            try {
                using (var key = Registry.CurrentUser.CreateSubKey(startup ? RunKey : Options)) {
                    if (!startup) key.SetValue("CloseToTray", item.Checked ? 0 : 1);
                    else if (item.Checked) key.DeleteValue(RunName, false);
                    else key.SetValue(RunName, StartupCommand(Application.ExecutablePath));
                }
            } catch (Exception) { PreferenceError(); }
            refresh();
        };
        return item;
    }

    void SessionChanged(object sender, Microsoft.Win32.SessionSwitchEventArgs args) {
        if (!IsHandleCreated || IsDisposed) return;
        try { BeginInvoke(new Action(delegate {
            ClearCards();
            if (args.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) pipLocked = true;
            if (args.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) pipLocked = false;
            UpdatePip();
        })); }
        catch (InvalidOperationException) { }
    }

    void StartTray() {
        Microsoft.Win32.SystemEvents.SessionSwitch += SessionChanged;
        tray = new ContextMenuStrip();
        alerts = new NotifyIcon {Icon = Icon, Text = "Inner Circle", ContextMenuStrip = tray};
        tray.Items.Add(ru ? "Открыть Inner Circle" : "Open Inner Circle", null, delegate { RestoreWindow(); });
        tray.Items.Add(new ToolStripSeparator());
        tray.Items.Add(Option(ru ? "Сворачивать в трей при закрытии" : "Close to tray", false));
        if (IsInstalled())
            tray.Items.Add(Option(ru ? "Запускать при входе в Windows" : "Start with Windows", true));
        tray.Items.Add(new ToolStripSeparator());
        tray.Items.Add(ru ? "Выйти" : "Exit", null, delegate { exiting = true; Close(); });
        alerts.MouseClick += (s,e) => { if (e.Button == MouseButtons.Left) RestoreWindow(); };
        alerts.BalloonTipClicked += delegate { RestoreWindow(); };
        alerts.Visible = true;
        reconnect.Tick += delegate {
            reconnect.Stop();
            if (background && !Visible && web == null) OpenServer();
        };
    }

    void RestoreWindow() {
        background = false;
        reconnect.Stop();
        if (!Visible) {
            ShowInTaskbar = true;
            Opacity = 1;
            Show();
        }
        if (WindowState == FormWindowState.Minimized)
            WindowState = maximized ? FormWindowState.Maximized : FormWindowState.Normal;
        Activate();
        if (loaded && web != null) web.Focus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (exiting || !closeToTray || e.CloseReason != CloseReason.UserClosing) SetPip(false);
        if (!smoke && !exiting && closeToTray && e.CloseReason == CloseReason.UserClosing) {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        ClearCards();
        Microsoft.Win32.SystemEvents.SessionSwitch -= SessionChanged;
        reconnect.Dispose();
        if (alerts != null) {
            alerts.Visible = false;
            alerts.Dispose();
            alerts = null;
        }
        if (tray != null) tray.Dispose();
        base.OnFormClosed(e);
    }
}
