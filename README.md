![Inner Circle for Windows by 4vrs](pictures/inner-circle-windows.png)

# Inner Circle for Windows

Both executables embed the Inner Circle mark in 11 sizes from 16 to 256 pixels. The build checks each icon frame. Check the taskbar and notification area at 100%, 125%, 150% and 200% scaling.

Version 2026.12.6 · Windows 10/11 x64 · .NET Framework 4.8 and Microsoft Edge WebView2 Runtime

Windows is a linked client under the mobile-primary policy. Approve sign-in on your phone. The existing per-server browser profile is reused. When migrating, keep this profile until you have opened older messages on the phone. The Windows marker is for UI guidance only and confers no authority. Test that first mobile enrollment cannot be started here, then approve a Windows login on the phone and verify message history.

Extract the entire portable archive and launch **InnerCircle.exe**. Keep InnerCircle.exe.config, the DLLs and notices alongside it. The standalone EXE bundles these files. Windows Forms uses PerMonitorV2 on supported Windows versions so each display uses its own DPI. The build checks both executables with --check-dpi without opening a session. To verify visually, move the window between displays at 100% and 150% and check the sign-in form and Devices after resizing. The preview is unsigned. Enter your trusted HTTPS server and choose Connect. The launcher follows the Windows language (Russian or English). The server provides the language selector, authentication, chat interface, calls and device approval.

The server supplies executable web content. Verify its address before entering credentials. Each HTTPS origin has its own persistent WebView2 profile in `%LOCALAPPDATA%\InnerCircle\Desktop`. The launcher stores the last server address. The web client stores device keys and manages remembered sign-ins. Changing servers closes calls and preserves that profile. Sign out in Inner before switching on shared computers. Clearing the profile can remove keys required for chat history.

For a single download, use the **x64.exe** attached to the [Windows preview](https://github.com/dk-1983/inner-circle-windows/releases). It unpacks the same client and WebView2 libraries into a fresh temporary directory on each launch and cleans up on exit. The persistent profile stays in LocalAppData. The build creates this launcher in `obj/InnerCircle-Portable.exe`. The same smoke check works with the launcher.

The Change server bar follows the server’s light, dark or green theme immediately. The native title bar uses the same palette where Windows supports custom caption colors. Windows high contrast takes priority. Switch between all three themes and restore the window from the tray to check the selected colors.

## Windows setup and tray

Download **InnerCircle-Setup-x64.exe** for a per-user installation. Exit any running copy from the tray before updating. Setup creates a Start menu shortcut and selects **Start Inner Circle in the notification area when I sign in to Windows** on first install. Clear it to opt out. The installed client also offers this switch in the tray. Windows Startup Apps can independently block automatic launch. Portable copies do not register for startup.

Click the tray icon or launch Inner Circle again to open the existing window. Right-click for **Open Inner Circle**, **Close to tray** (on by default), startup (installed client only) and **Exit**. Closing to the tray keeps the WebView, notifications and any call running. Exit stops them. Sign out separately on shared computers. Removing the application keeps the profile and device keys.

At Windows sign-in, the installed client starts hidden and reconnects only to a previously saved server. Open the window to sign in if your session has expired. Background alerts require a remembered active session, notifications enabled in Inner, a network connection and Windows notification permissions.

Verify by enabling notifications and closing the window. Send a message from another account, click the alert and check that only one window opens. Disable Close to tray and confirm that closing the window stops the process. Re-enable the setting, opt out of startup, then update and verify the preference remains off.

## Build and verification

Run `node build.mjs` with Node.js 22+ on Windows x64. The build downloads a pinned Inno Setup compiler and WebView2 SDK from NuGet, verifies SHA-256, runs origin and profile tests and writes the portable files to `bin`. The .NET Framework compiler, curl and tar must be available.

Optional online smoke check in PowerShell, using an isolated temporary profile without credentials

```powershell
(Start-Process .\bin\InnerCircle.exe -ArgumentList '--smoke-test' -Wait -PassThru -WindowStyle Hidden).ExitCode
```

Exit code zero confirms the Inner page at https://ic.4vrs.store loaded with Web Crypto and IndexedDB available. For device testing, sign in with a test account, approve the pending request on its primary device, open an encrypted chat and check a call with microphone and camera permissions. Sign out and confirm a restart requires authentication. The app must be running in the tray or on screen for calls.

## Password recovery

Choose **Forgot password?** after checking the server address. The selected server opens its recovery form inside the app. Request a link by verified email, enter a code from a verified phone, or paste a recovery link from the administrator. After saving, sign in again. This requires a server with the recovery interface (2026.12.5 or later). To test, cancel once, then complete a reset on a test account and verify that the password field is empty and the new password works.

## Desktop alerts

Use Settings → Enable notifications with server 2026.12.9 or later. A test alert should appear. New calls and messages use the Inner event stream while the app is running, including when minimized. Using Exit in the tray stops delivery. Check Windows notification settings and Do not disturb if the test is silent. The per-account preference is stored in the existing WebView2 profile. Keep the profile when upgrading the executable.

Only fixed localized event types from the selected HTTPS origin can trigger a system tray balloon. No message content, login, phone number, chat IDs or credentials cross this bridge. To verify, enable alerts, minimize the app and send a message from another account. Check that clicking the notification restores the window, then disable alerts and check that delivery stops.