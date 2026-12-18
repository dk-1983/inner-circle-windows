using System;
using System.Runtime.InteropServices;


internal static class DpiCheck {
    [DllImport("user32.dll")]
    static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
    [DllImport("user32.dll")]
    static extern bool AreDpiAwarenessContextsEqual(IntPtr left, IntPtr right);

    // Check the actual process and packaged configuration without logging in.
    internal static int Run() {
        using (var form = new InnerWindow(System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString()), true)) {
            IntPtr context = GetWindowDpiAwarenessContext(form.Handle);
            return AreDpiAwarenessContextsEqual(context, new IntPtr(-4)) ? 0 : 1;
        }
    }
}
