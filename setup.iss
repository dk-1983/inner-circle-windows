#define AppVersion GetFileVersion("bin\InnerCircle.exe")
[Setup]
AppId=4vrs.InnerCircle
AppName=Inner Circle
AppPublisher=4vrs
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
DefaultDirName={localappdata}\Programs\Inner Circle
DisableDirPage=yes
DisableProgramGroupPage=yes
UsePreviousTasks=no
SetupIconFile=InnerCircle.ico
UninstallDisplayIcon={app}\InnerCircle.exe
OutputDir=obj
OutputBaseFilename=InnerCircle-Setup-x64
WizardStyle=modern
CloseApplications=no
RestartApplications=no
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[CustomMessages]
english.StartOnLogin=Start Inner Circle in the notification area when I sign in to Windows
russian.StartOnLogin=Запускать Inner Circle в трее при входе в Windows
english.OpenClient=Open Inner Circle
russian.OpenClient=Открыть Inner Circle

[Tasks]
Name: "startup"; Description: "{cm:StartOnLogin}"; Check: DefaultStartup
Name: "startup"; Description: "{cm:StartOnLogin}"; Check: not DefaultStartup; Flags: unchecked

[Files]
Source: "bin\InnerCircle.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\InnerCircle.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Microsoft.Web.WebView2.WinForms.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\WebView2-*.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Inner Circle"; Filename: "{app}\InnerCircle.exe"

[Registry]
Root: HKCU; Subkey: "Software\Classes\innercircle"; ValueType: string; ValueName: ""; ValueData: "URL:Inner Circle"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\innercircle"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\innercircle\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\InnerCircle.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "InnerCircle"; ValueData: """{app}\InnerCircle.exe"" --background"; Tasks: startup; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "InnerCircle"; Tasks: not startup; Flags: deletevalue uninsdeletevalue

[Run]
Filename: "{app}\InnerCircle.exe"; Description: "{cm:OpenClient}"; Flags: nowait postinstall skipifsilent

[Code]
function DefaultStartup: Boolean;
begin
  Result := not FileExists(ExpandConstant('{localappdata}\Programs\Inner Circle\InnerCircle.exe')) or
    RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'InnerCircle');
end;
