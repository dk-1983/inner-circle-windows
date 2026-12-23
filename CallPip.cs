using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal sealed partial class InnerWindow {
    Form pipWindow;
    bool pipReady, pipLocked, pipDismissed;

    void SetPip(bool ready) {
        if (pipReady != ready) pipDismissed = false;
        pipReady = ready;
        UpdatePip();
    }

    void UpdatePip() {
        bool away = WindowState == FormWindowState.Minimized || !Visible;
        if (!away) pipDismissed = false;
        if (!away || !pipReady || pipLocked || pipDismissed || smoke || web == null || IsDisposed) {
            var old = pipWindow;
            pipWindow = null;
            if (old != null) old.Close();
            return;
        }
        if (pipWindow != null) return;
        var area = Screen.FromControl(this).WorkingArea;
        var tile = new Form {
            Text = "Inner Circle", TopMost = true, ShowInTaskbar = false,
            FormBorderStyle = FormBorderStyle.SizableToolWindow,
            StartPosition = FormStartPosition.Manual, BackColor = Color.Black,
            ClientSize = new Size(320,180), MinimumSize = new Size(160,120)
        };
        pipWindow = tile;
        tile.Location = new Point(area.Right-tile.Width-16, area.Bottom-tile.Height-16);
        var image = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom,
            Cursor = Cursors.Hand, AccessibleName = ru ? "К звонку" : "Back to call" };
        tile.Controls.Add(image);
        image.Click += delegate { RestoreWindow(); };
        tile.KeyPreview = true;
        tile.KeyDown += (sender,e) => { if (e.KeyCode == Keys.Enter) RestoreWindow(); };
        var clock = new Timer { Interval = 80 };
        tile.FormClosed += delegate {
            if (pipWindow == tile) { pipWindow = null; pipDismissed = true; }
            clock.Dispose();
            if (image.Image != null) image.Image.Dispose();
        };
        clock.Tick += async delegate {
            clock.Stop();
            try {
                string result = await web.CoreWebView2.ExecuteScriptAsync("window.innerPipFrame?.()");
                if (pipWindow != tile) return;
                Image next = null;
                if (result != null && result.Length > 6 && result.Length < 524288) {
                    var bytes = Convert.FromBase64String(result.Trim('"'));
                    using (var stream = new MemoryStream(bytes))
                    using (var frame = Image.FromStream(stream)) {
                        if (frame.Width <= 480 && frame.Height <= 480) next = new Bitmap(frame);
                    }
                }
                var previous = image.Image;
                image.Image = next;
                if (previous != null) previous.Dispose();
            } catch (Exception) {
                if (pipWindow == tile) SetPip(false);
            } finally {
                if (pipWindow == tile) clock.Start();
            }
        };
        tile.Show();
        clock.Start();
    }
}
