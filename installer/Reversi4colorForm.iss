; Built by scripts/build-installer.ps1. Keep this file ASCII.
#ifndef AppVersion
  #error AppVersion must be supplied with /DAppVersion
#endif

[Setup]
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

[Files]
Source: "..\artifacts\app\Reversi4colorForm.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\artifacts\app\Reversi4colorForm.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Reversi4colorForm"; Filename: "{app}\Reversi4colorForm.exe"
Name: "{autodesktop}\Reversi4colorForm"; Filename: "{app}\Reversi4colorForm.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Reversi4colorForm.exe"; Description: "{cm:LaunchProgram,Reversi4colorForm}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := IsDotNetInstalled(net461, 0);
  if not Result then
    // This standard message is already translated.
    SuppressibleMsgBox(FmtMessage(SetupMessage(msgWinVersionTooLowError), ['.NET Framework', '4.6.1']), mbCriticalError, MB_OK, IDOK);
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
