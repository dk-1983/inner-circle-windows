using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: System.Reflection.AssemblyVersion("2026.12.10.0")]
[assembly: System.Reflection.AssemblyProduct("Inner Circle")]

internal sealed partial class InnerWindow : Form {
    readonly bool ru = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
    readonly TextBox address = new TextBox();
    readonly Button recovery = new Button();
    readonly Button connect = new Button();
    readonly Button change = new Button();
    readonly Label feedback = new Label();
    readonly Panel card = new Panel();
    readonly Panel header = new Panel();
    readonly string root;
    readonly bool smoke;
    WebView2 web;

    string pendingContact;
    string connectedOrigin;

    void DeliverContact() {
        var core = web == null ? null : web.CoreWebView2;
        if (core == null || connectedOrigin == null || !Origin.Contact(pendingContact) ||
            !Origin.Allows(connectedOrigin,core.Source)) return;
        string link = pendingContact;
        pendingContact = null;
        if (!link.StartsWith("innercircle://" + new Uri(connectedOrigin).Authority + "/contact/",StringComparison.Ordinal)) return;
        // The allowlist excludes quotes, escapes, query strings and fragments.
        core.ExecuteScriptAsync("window.innerContactLink?.('" + link + "')");
    }

    void ReceiveContact(System.IO.MemoryMappedFiles.MemoryMappedViewAccessor inbox) {
        int length = inbox.ReadInt32(0);
        if (length < 1 || length > 350) return;
        byte[] bytes = new byte[length];
        inbox.ReadArray(4,bytes,0,length);
        inbox.Write(0,0);
        string link = System.Text.Encoding.ASCII.GetString(bytes);
        if (Origin.Contact(link)) {
            pendingContact = link;
            DeliverContact();
        }
    }

    [STAThread]
    static int Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "--check-card") return CardCheck.Run();
        if (args.Length == 1 && args[0] == "--check-dpi") return DpiCheck.Run();
        if (args.Length == 1 && args[0] == "--check-tray") return CheckTray();
        bool silent = args.Length == 1 && args[0] == "--background";
        bool test = args.Length == 1 && args[0] == "--smoke-test";
        string path = test ? Path.Combine(Path.GetTempPath(), "InnerSmoke-" + Guid.NewGuid())
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InnerCircle", "Desktop");
        if (test) {
            using (var window = new InnerWindow(path, true)) Application.Run(window);
            return Environment.ExitCode;
        }
        bool first;
        string name = @"Local\InnerCircle.Desktop." + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        string contact = args.Length == 1 && Origin.Contact(args[0]) ? args[0] : null;
        using (var map = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateOrOpen(name+".Contact", 512))
        using (var inbox = map.CreateViewAccessor())
        using (var wake = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, name, out first)) {
            if (!first) {
                if (contact != null) {
                    var bytes = System.Text.Encoding.ASCII.GetBytes(contact);
                    inbox.WriteArray(4,bytes,0,bytes.Length);
                    inbox.Write(0,bytes.Length);
                }
                if (!silent) wake.Set();
                return 0;
            }
            using (var window = new InnerWindow(path, false, silent)) {
                window.pendingContact = contact;
                var handle = window.Handle;
                var registration = System.Threading.ThreadPool.RegisterWaitForSingleObject(wake, delegate {
                    try { window.BeginInvoke(new Action(delegate { window.RestoreWindow(); window.ReceiveContact(inbox); })); }
                    catch (InvalidOperationException) { /* Already closing. */ }
                }, null, -1, false);
                try { Application.Run(window); }
                finally { registration.Unregister(null); }
            }
        }
        return Environment.ExitCode;
    }

    internal InnerWindow(string path, bool test, bool silent = false) {
        root = path;
        smoke = test;
        Text = "Inner Circle  ·  2026.12.10";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1160,820);
        MinimumSize = new Size(540,480);
        Font = new Font("Segoe UI", 11);
        BackColor = Color.FromArgb(25,26,30);
        ForeColor = Color.WhiteSmoke;
        card.Size = new Size(460,340);
        card.BackColor = Color.FromArgb(35,36,41);
        var title = new Label {Text = "Inner Circle", Font = new Font(Font.FontFamily,21,FontStyle.Bold)};
        title.SetBounds(75,28,345,48);
        var logo = new PictureBox {Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.CenterImage};
        logo.SetBounds(28,27,42,48);
        var prompt = new Label {Text = ru ? "Адрес сервера" : "Server address"};
        prompt.SetBounds(32,98,396,28);
        address.AccessibleName = prompt.Text;
        address.SetBounds(32,129,396,36);
        address.Font = new Font(Font.FontFamily,14);
        address.BackColor = BackColor;
        address.ForeColor = ForeColor;
        address.Text = "ic.4vrs.store";
        feedback.SetBounds(32,235,396,92);
        Feedback.Show(feedback, Notice.Trust, ru);
        connect.Text = ru ? "Подключиться" : "Connect";
        connect.SetBounds(32,175,190,46);
        recovery.SetBounds(232,175,196,46);
        recovery.FlatStyle = FlatStyle.Flat;
        recovery.Text = ru ? "Забыли пароль?" : "Forgot password?";
        recovery.Click += delegate { OpenServer(true); };
        connect.FlatStyle = FlatStyle.Flat;
        connect.BackColor = Color.FromArgb(183,191,255);
        connect.ForeColor = BackColor;
        connect.Click += delegate { OpenServer(); };
        card.Controls.AddRange(new Control[]{address,connect,recovery,title,logo,prompt,feedback});
        Controls.Add(card);
        Resize += delegate { CenterCard(); };
        CenterCard();
        AcceptButton = connect;
        header.Height = 40;
        header.Dock = DockStyle.Top;
        change.Text = ru ? "Сменить сервер" : "Change server";
        change.Dock = DockStyle.Right;
        change.Width = 180;
        change.FlatStyle = FlatStyle.Flat;
        change.FlatAppearance.BorderSize = 0;
        change.Click += delegate {
            if (MessageBox.Show(this, ru ? "Закрыть окно чатов? Звонок прервётся. Сохранённый вход останется на устройстве."
                : "Close chats? This ends calls and keeps remembered sessions on this device.",
                "Inner Circle", MessageBoxButtons.OKCancel) == DialogResult.OK) Reset(Notice.Trust);
        };
        header.Controls.Add(change);
        Controls.Add(header);
        header.Visible = false;
        ResumeLayout(true);
        CenterCard();
        try {
            string file = Path.Combine(root,"server.txt");
            if (File.Exists(file)) {
                string saved = Origin.Parse(File.ReadAllText(file));
                rememberServer = saved != null;
                if (rememberServer) address.Text = saved;
            }
        } catch (IOException) { Feedback.Show(feedback, Notice.Profile, ru); }
          catch (UnauthorizedAccessException) { Feedback.Show(feedback, Notice.Profile, ru); }
        if (!smoke) {
            StartTray();
            background = silent;
            if (background) { ShowInTaskbar = false; Opacity = 0; }
        }
        VisibleChanged += delegate { UpdatePip(); };
        Resize += delegate {
            UpdatePip();
            if (WindowState != FormWindowState.Minimized)
                maximized = WindowState == FormWindowState.Maximized;
        };
        Shown += delegate {
            if (background) {
                Hide();
                if (rememberServer) OpenServer();
                return;
            }
            var area = Screen.FromControl(this).WorkingArea;
            if (Width > area.Width || Height > area.Height) WindowState = FormWindowState.Maximized;
            address.Focus();
            address.SelectAll();
            if (pendingContact != null && rememberServer) OpenServer();
            if (smoke) {
                Environment.ExitCode = 1;
                Opacity = 0;
                var timer = new Timer { Interval = 30000 };
                timer.Tick += delegate { timer.Stop(); Close(); };
                timer.Start();
                Hide();
                OpenServer();
            }
        };
    }

    void CenterCard() {
        card.Location = new Point((ClientSize.Width-card.Width)/2,(ClientSize.Height-card.Height)/2);
    }

    void Reset(Notice notice) {
        ApplyTheme("inner:theme:dark");
        SetPip(false);
        loaded = false;
        if (background && notice == Notice.Offline) reconnect.Start();
        var old = web;
        ClearCards();
        connectedOrigin = null;
        web = null;
        if (old != null) old.Dispose();
        Text = "Inner Circle  ·  2026.12.10";
        header.Visible = false;
        CenterCard();
        card.Visible = recovery.Enabled = connect.Enabled = address.Enabled = true;
        AcceptButton = connect;
        Feedback.Show(feedback,notice,ru);
        address.Focus();
        if (smoke) Close();
    }

    async void OpenServer(bool recover = false) {
        if (web != null) return;
        string origin = Origin.Parse(address.Text);
        if (origin == null) { Feedback.Show(feedback,Notice.InvalidServer,ru); return; }
        address.Enabled = recovery.Enabled = connect.Enabled = false;
        AcceptButton = null;
        Feedback.Show(feedback,Notice.Connecting,ru);
        var view = new WebView2 { Dock = DockStyle.Fill, Visible = false, DefaultBackgroundColor = BackColor };
        web = view;
        Controls.Add(view);
        view.BringToFront();
        try {
            var environment = await CoreWebView2Environment.CreateAsync(null,Path.Combine(root,Origin.Profile(origin)));
            if (view != web || IsDisposed) return;
            await view.EnsureCoreWebView2Async(environment);
            if (view != web || IsDisposed) return;
            var core = view.CoreWebView2;
            // Routing hint only. The server independently verifies mobile proofs.
            core.Settings.UserAgent += " InnerCircleWindows/2 InnerCircleCards/1 InnerCircleEvents/2";
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = true;
            core.WebMessageReceived += (s,e) => {
                if (web != view || IsDisposed || !Origin.Allows(origin,e.Source)
                    || !Origin.Allows(origin,core.Source)) return;
                string message;
                try { message = e.TryGetWebMessageAsString(); }
                catch (ArgumentException) { return; }
                if (message == "inner:pip:on" || message == "inner:pip:off") {
                    SetPip(message == "inner:pip:on");
                    return;
                }
                if (message == null || DesktopMessage(message) || ApplyTheme(message)) return;
                string text = Feedback.Alert(message);
                if (text == null) return;
                if (smoke) {
                    if (message == "inner:test:en" && currentTheme == "inner:theme:green") Environment.ExitCode = 0;
                    Close();
                    return;
                }
                if (alerts == null) return;
                alerts.ShowBalloonTip(5000, "Inner Circle", text, ToolTipIcon.Info);
            };
            core.ProcessFailed += delegate { if (web == view) SetPip(false); };
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.NewWindowRequested += (s,e) => e.Handled = true;
            core.PermissionRequested += (s,e) => {
                if (!Origin.Allows(origin,e.Uri)) e.State = CoreWebView2PermissionState.Deny;
            };
            bool blocked = false;
            core.NavigationStarting += (s,e) => {
                blocked = !Origin.Allows(origin,e.Uri);
                if (blocked) e.Cancel = true;
                else { SetPip(false); ClearCards(); }
            };
            core.NavigationCompleted += async (s,e) => {
                if (web != view || IsDisposed) return;
                if (!e.IsSuccess || e.HttpStatusCode >= 400) {
                    if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled && !blocked) return;
                    if (!loaded) Reset(blocked ? Notice.Blocked : Notice.Offline);
                    return;
                }
                if (!Origin.Allows(origin,core.Source)) { Reset(Notice.Blocked); return; }
                if (!recover) {
                    connectedOrigin = origin;
                    DeliverContact();
                }
                try { await core.ExecuteScriptAsync(ObserveTheme); }
                catch (Exception) { if (smoke) Close(); }
                if (view != web || IsDisposed) return;
                if (smoke) {
                    try {
                        var result = await core.ExecuteScriptAsync("!!(document.getElementById('chat-contacts') && window.crypto.subtle && window.indexedDB)");
                        if (result == "true") {
                            await core.ExecuteScriptAsync("document.documentElement.dataset.theme='green'");
                            await core.ExecuteScriptAsync("window.chrome.webview.postMessage('inner:test:en')");
                            return;
                        }
                    } catch (Exception) { Environment.ExitCode = 1; }
                    Close();
                    return;
                }
                if (loaded) return;
                try { File.WriteAllText(Path.Combine(root,"server.txt"),origin); }
                catch (IOException) { Reset(Notice.Profile); return; }
                catch (UnauthorizedAccessException) { Reset(Notice.Profile); return; }
                Text = "Inner Circle  ·  " + origin + "  ·  2026.12.10";
                card.Visible = false;
                loaded = header.Visible = view.Visible = true;
                view.Focus();
            };
            core.Navigate(origin + (recover ? "/?recover" : "/"));
        } catch (Exception) { if (view == web && !IsDisposed) Reset(Notice.Runtime); }
    }
}
