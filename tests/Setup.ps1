# Run only on a fresh hosted CI runner. Never exercise setup in a developer profile.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Requires a disposable GitHub-hosted runner'
}
$dir = Join-Path $env:LOCALAPPDATA 'Programs\Inner Circle'
$exe = Join-Path $dir 'InnerCircle.exe'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
function Get-StartupEntry {
    (Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue).InnerCircle
}
if ((Test-Path -LiteralPath $dir) -or (Get-StartupEntry)) { throw 'Profile not empty' }
function Invoke-Installer([string]$Path, [string[]]$Extra = @()) {
    $log = Join-Path $env:RUNNER_TEMP 'InnerSetup.log'
    $flags = @("/LOG=`"$log`"",'/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/CURRENTUSER') + $Extra
    $process = Start-Process -FilePath $Path -ArgumentList $flags -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) { Get-Content -LiteralPath $log -Tail 22; throw "Setup failed $($process.ExitCode)" }
}

$setup = (Resolve-Path 'obj\InnerCircle-Setup-x64.exe').Path
Invoke-Installer $setup
if ((Get-StartupEntry) -ne ('"' + $exe + '" --background')) { throw 'Startup default missing' }
& $exe --check-tray | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Installed tray check failed' }
Invoke-Installer $setup @('/TASKS=!startup')
if (Get-StartupEntry) { throw 'Startup opt-out failed' }
Invoke-Installer $setup
if (Get-StartupEntry) { throw 'Upgrade reset startup preference' }
Invoke-Installer (Join-Path $dir 'unins000.exe')
if ((Test-Path -LiteralPath $exe) -or (Get-StartupEntry)) { throw 'Uninstall failed' }
