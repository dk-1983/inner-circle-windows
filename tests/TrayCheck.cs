using System;
using System.IO;
using System.Windows.Forms;

internal sealed partial class InnerWindow {
    internal static int CheckTray() {
        string profile = Path.Combine(Path.GetTempPath(), "InnerTray-" + Guid.NewGuid());
        using (var window = new InnerWindow(profile, false, true)) {
            int result = 1;
            window.Shown += delegate {
                window.BeginInvoke(new Action(delegate {
                    try {
                        if (window.Visible || window.web != null || !window.alerts.Visible) return;
                        window.RestoreWindow();
                        if (!window.Visible || !window.ShowInTaskbar || window.Opacity != 1) return;
                        foreach (var name in new[]{"light","green","dark"}) {
                            if (!window.ApplyTheme("inner:theme:" + name)) return;
                            if (window.change.BackColor != window.header.BackColor ||
                                window.change.ForeColor == window.change.BackColor) return;
                        }
                        if (window.ApplyTheme("inner:theme:unknown")) return;
                        window.closeToTray = true;
                        window.Close();
                        if (window.Visible || window.IsDisposed || !window.alerts.Visible) return;
                        window.Reset(Notice.Trust);
                        if (!window.alerts.Visible) return;
                        window.tray.Items[0].PerformClick();
                        if (!window.Visible) return;
                        if (StartupCommand(@"C:\Program Files\Inner Circle\InnerCircle.exe") !=
                            "\"C:\\Program Files\\Inner Circle\\InnerCircle.exe\" --background") return;
                        result = 0;
                    } finally {
                        if (!window.IsDisposed) window.tray.Items[window.tray.Items.Count-1].PerformClick();
                    }
                }));
            };
            Application.Run(window);
            return window.alerts == null ? result : 1;
        }
    }
}
