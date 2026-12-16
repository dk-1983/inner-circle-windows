![Inner Circle for Windows by 4vrs](pictures/inner-circle-windows.png)

# Inner Circle for Windows

Version 2026.12.3 · Windows 10/11 x64 · .NET Framework 4.8 and Microsoft Edge WebView2 Runtime

Windows is a linked client under the mobile-primary policy. Approve sign-in on your phone. The existing per-server browser profile is reused. When migrating, keep this profile until you have opened older messages on the phone. The Windows marker is for UI guidance only and confers no authority. Test that first mobile enrollment cannot be started here, then approve a Windows login on the phone and verify message history.

Extract the entire portable archive and launch **InnerCircle.exe**. Keep the DLLs and notices alongside it. The preview is unsigned. Enter your trusted HTTPS server and choose Connect. The launcher follows the Windows language (Russian or English). The server provides the language selector, authentication, chat interface, calls and device approval.

The server supplies executable web content. Verify its address before entering credentials. Each HTTPS origin has its own persistent WebView2 profile in `%LOCALAPPDATA%\InnerCircle\Desktop`. The launcher stores the last server address. The web client stores device keys and manages remembered sign-ins. Changing servers closes calls and preserves that profile. Sign out in Inner before switching on shared computers. Clearing the profile can remove keys required for chat history.

For a single download, use the **x64.exe** attached to the [Windows preview](https://github.com/dk-1983/inner-circle-windows/releases). It unpacks the same client and WebView2 libraries into a fresh temporary directory on each launch and cleans up on exit. The persistent profile stays in LocalAppData. The build creates this launcher in `obj/InnerCircle-Portable.exe`. The same smoke check works with the launcher.

## Build and verification

Run `node build.mjs` with Node.js 22+ on Windows x64. The build downloads a pinned WebView2 SDK from NuGet, verifies SHA-256, runs origin and profile tests and writes the portable files to `bin`. The .NET Framework compiler, curl and tar must be available.

Optional online smoke check in PowerShell, using an isolated temporary profile without credentials

```powershell
(Start-Process .\bin\InnerCircle.exe -ArgumentList '--smoke-test' -Wait -PassThru -WindowStyle Hidden).ExitCode
```

Exit code zero confirms the Inner page at https://ic.4vrs.store loaded with Web Crypto and IndexedDB available. For device testing, sign in with a test account, approve the pending request on its primary device, open an encrypted chat and check a call with microphone and camera permissions. Sign out and confirm a restart requires authentication. The app must remain open for calls. Background delivery after exit is not implemented.

## Password recovery

Choose **Forgot password?** after checking the server address. The selected server opens its recovery form inside the app. Request a link by verified email, enter a code from a verified phone, or paste a recovery link from the administrator. After saving, sign in again. This requires a server with the recovery interface (2026.12.5 or later). To test, cancel once, then complete a reset on a test account and verify that the password field is empty and the new password works.
