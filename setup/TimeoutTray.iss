; Inno Setup script for the per-user installer. build.ps1 compiles it.

#define App "TimeoutTray"
#define Exe "TimeoutTray.exe"
#define Version GetVersionNumbersString("..\bin\" + Exe)
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={#App}
AppName={#App}
AppVersion={#Copy(Version, 1, RPos(".", Version) - 1)}
AppPublisher=Burak Enez
AppPublisherURL=https://github.com/burakenez/timeout-tray
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#App}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\app.ico
UninstallDisplayName={#App}
UninstallDisplayIcon={app}\{#Exe}
WizardStyle=modern
OutputDir=..\bin
OutputBaseFilename={#App}-Setup
; CloseApp below does this instead, because it also closes a portable copy.
CloseApplications=no
; The app can change the startup option itself, so old answers may be out of date.
UsePreviousTasks=no

[Tasks]
Name: startup; Description: "Start with Windows"; Flags: unchecked; Check: not StartsWithWindows
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\bin\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\{#Exe}"
Name: "{autodesktop}\{#App}"; Filename: "{app}\{#Exe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#App}"; ValueData: """{app}\{#Exe}"""; Tasks: startup

[Run]
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchProgram,{#App}}"; Flags: nowait postinstall skipifsilent

[Code]
function StartsFrom(Folder: String): Boolean;
var
  Command: String;
begin
  Result := RegQueryStringValue(HKCU, '{#RunKey}', '{#App}', Command) and
    (CompareText(Command, '"' + AddBackslash(Folder) + '{#Exe}"') = 0);
end;

function StartsWithWindows: Boolean;
begin
  Result := StartsFrom(WizardDirValue);
end;

{ A running app locks its exe, and only one copy can run at a time. }
procedure CloseApp;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#Exe}', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseApp;
  Result := '';
end;

{ Windows may briefly lock a shortcut, and Inno Setup tries to delete it only once. }
procedure DeleteShortcut(Name: String);
var
  I: Integer;
begin
  for I := 1 to 20 do
  begin
    if not FileExists(Name) or DeleteFile(Name) then Exit;
    Sleep(250);
  end;
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usPostUninstall then
    DeleteShortcut(ExpandConstant('{autoprograms}\{#App}.lnk'));
  if Step <> usUninstall then Exit;
  CloseApp;
  { Keeps the startup entry if it belongs to a portable copy. }
  if StartsFrom(ExpandConstant('{app}')) then
    RegDeleteValue(HKCU, '{#RunKey}', '{#App}');
end;
