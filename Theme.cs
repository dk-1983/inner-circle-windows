using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class InnerWindow {
    // Listen only to the top-level Inner page. The native side accepts three fixed names.
    const string ObserveTheme = @"(() => {
        if (window !== window.top) return;
        const publish = () => window.chrome.webview.postMessage('inner:theme:' + document.documentElement.dataset.theme);
        new MutationObserver(publish).observe(document.documentElement,
            {attributes: true, attributeFilter: ['data-theme']});
        publish();
    })()";

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    string currentTheme;
    bool ApplyTheme(string message) {
        Color paper, ink, wash;
        // Match --paper, --ink and --wash from Inner's app header.
        switch (message) {
        case "inner:theme:light":
            paper = Color.White; ink = Color.FromArgb(35,36,42); wash = Color.FromArgb(233,236,251); break;
        case "inner:theme:green":
            paper = Color.FromArgb(32,39,34); ink = Color.FromArgb(241,243,233); wash = Color.FromArgb(48,69,55); break;
        case "inner:theme:dark":
            paper = Color.FromArgb(35,36,40); ink = Color.FromArgb(240,240,243); wash = Color.FromArgb(52,58,88); break;
        default: return false;
        }
        currentTheme = message;
        bool contrast = SystemInformation.HighContrast;
        header.BackColor = change.BackColor = contrast ? SystemColors.Control : paper;
        header.ForeColor = change.ForeColor = contrast ? SystemColors.ControlText : ink;
        change.FlatAppearance.MouseOverBackColor = change.FlatAppearance.MouseDownBackColor =
            contrast ? SystemColors.Control : wash;
        if (IsHandleCreated) {
            int dark = !contrast && message != "inner:theme:light" ? 1 : 0;
            int caption = contrast ? -1 : ColorTranslator.ToWin32(paper);
            int text = contrast ? -1 : ColorTranslator.ToWin32(ink);
            // Unsupported attributes leave the system title bar intact.
            DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            DwmSetWindowAttribute(Handle, 35, ref caption, 4);
            DwmSetWindowAttribute(Handle, 36, ref text, 4);
        }
        return true;
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        ApplyTheme(currentTheme ?? "inner:theme:dark");
    }

    protected override void OnSystemColorsChanged(EventArgs e) {
        base.OnSystemColorsChanged(e);
        if (currentTheme != null) ApplyTheme(currentTheme);
    }
}
