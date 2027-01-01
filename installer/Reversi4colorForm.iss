; Built by scripts/build-installer.ps1. Keep this file ASCII.
#ifndef AppVersion
  #error AppVersion must be supplied with /DAppVersion
#endif

#ifndef AppDir
  #define AppDir "..\artifacts\app"
#endif
; Only tests use "no": on a CI machine, closing another program can freeze the machine.
#ifndef CloseApps
  #define CloseApps "yes"
#endif
[Setup]
CloseApplications={#CloseApps}
; Never change this ID: updates find the installed app by it.
AppId={{268DA31E-E2FB-458F-93B4-B18AF000548C}
AppName=Reversi4colorForm
AppVersion={#AppVersion}
AppVerName=Reversi4colorForm {#AppVersion}
UninstallDisplayName=Reversi4colorForm
AppPublisher=Y.Y Magic
AppPublisherURL=https://github.com/yuta-yoshinaga/reversi4colorform
AppSupportURL=https://github.com/yuta-yoshinaga/reversi4colorform
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Reversi4colorForm
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.14393
SetupIconFile=..\Reversi4colorForm\favicon.ico
UninstallDisplayIcon={app}\Reversi4colorForm.exe
OutputDir=..\artifacts\installer
OutputBaseFilename=Reversi4colorForm-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[InstallDelete]
Type: files; Name: "{app}\Reversi4colorForm.exe.config"

[Files]
Source: "{#AppDir}\Reversi4colorForm.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppDir}\DOTNET-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppDir}\DOTNET-THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Reversi4colorForm"; Filename: "{app}\Reversi4colorForm.exe"
Name: "{autodesktop}\Reversi4colorForm"; Filename: "{app}\Reversi4colorForm.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Reversi4colorForm.exe"; Description: "{cm:LaunchProgram,Reversi4colorForm}"; Flags: nowait postinstall skipifsilent; Check: not IsUpdate
Filename: "{app}\Reversi4colorForm.exe"; Flags: nowait; Check: IsUpdate

[Code]
// Released apps start the installer with /UPDATE=1 (Model/ReversiUpdater.cs), so this must keep working.
function IsUpdate(): Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

// Windows may keep the exe locked for a moment after the app has ended, so try for 3 seconds.
function IsAppLocked(AppPath: string): Boolean;
var
  LockFile: TFileStream;
  Retry: Integer;
begin
  Result := True;
  for Retry := 0 to 12 do
  begin
    try
      LockFile := TFileStream.Create(AppPath, fmOpenReadWrite or fmShareExclusive);
      LockFile.Free;
      Result := False;
      Exit;
    except
    end;
    if Retry < 12 then
      Sleep(250);
  end;
end;

// This runs before [InstallDelete], so an update that cannot go on leaves the old version whole.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  AppPath: string;
  Retry: Integer;
begin
  Result := '';
  AppPath := ExpandConstant('{app}\Reversi4colorForm.exe');
  if IsUpdate() and FileExists(AppPath) then
  begin
    for Retry := 1 to 10 do
      if not IsAppLocked(AppPath) then
        Exit;
    Result := 'Reversi4colorForm is still running, so it was not updated. Close it and try again.';
  end;
end;

// An uninstall while the app is open would leave a part of it behind.
function InitializeUninstall(): Boolean;
var
  AppPath: string;
begin
  Result := True;
  AppPath := ExpandConstant('{app}\Reversi4colorForm.exe');
  if not FileExists(AppPath) then
    Exit;
  while IsAppLocked(AppPath) do
    if SuppressibleMsgBox(FmtMessage(SetupMessage(msgUninstallAppRunningError), ['Reversi4colorForm']), mbError, MB_OKCANCEL, IDCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
end;
