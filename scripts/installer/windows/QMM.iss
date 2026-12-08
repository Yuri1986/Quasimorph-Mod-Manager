; QMM's Windows installer (ADR 0014). Inno Setup installs Velopack's portable layout (Update.exe, current\, the
; .portable marker) into a folder the user chooses, and owns the shortcuts and the uninstall entry; Velopack only applies
; updates, and skips the shortcuts and the entry because of the marker. packages.yml compiles it on the Windows runner:
;   ISCC /DAppVersion=<SemVer> /DNumericVersion=<x.y.z> /DSourceDir=<unzipped portable zip> /DIconFile=<.ico>
;        /DOutputDir=<folder> /DOutputName=<file name without .exe> scripts\installer\windows\QMM.iss
; Silent install (tests): /VERYSILENT /SUPPRESSMSGBOXES /NORESTART [/DIR=<folder>] [/TASKS="startmenuicon,desktopicon"]
; Silent uninstall keeps QMM's data unless /DELETEDATA is given: unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /DELETEDATA

#ifndef AppVersion
  #error Pass /DAppVersion=<version>
#endif
#ifndef NumericVersion
  #error Pass /DNumericVersion=<major.minor.patch>
#endif
#ifndef SourceDir
  #error Pass /DSourceDir=<folder with Velopack's portable layout>
#endif
#ifndef IconFile
  #error Pass /DIconFile=<path to QMM.ico>
#endif
#ifndef OutputDir
  #define OutputDir "."
#endif
#ifndef OutputName
  #define OutputName "QMM-Setup"
#endif

#define AppName "Quasimorph Mod Manager"
#define RepositoryUrl "https://github.com/Yuri1986/Quasimorph-Mod-Manager"

; Velopack's root stub starts current\QMM.exe and keeps a path that survives updates; fall back to the app itself.
#if FileExists(AddBackslash(SourceDir) + "QMM.exe")
  #define MainExe "QMM.exe"
#else
  #define MainExe "current\QMM.exe"
#endif

[Setup]
; Never change the AppId: it names the uninstall entry (HKCU\...\Uninstall\{AppId}_is1), which QMM updates after a
; self-update (WindowsUninstallEntry.Key) and which upgrades find the previous folder by.
AppId={{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Yuri1986
AppPublisherURL={#RepositoryUrl}
AppSupportURL={#RepositoryUrl}/issues
AppUpdatesURL={#RepositoryUrl}/releases
VersionInfoVersion={#NumericVersion}
VersionInfoProductVersion={#NumericVersion}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup
; Per user, no administrator rights: Velopack must be able to replace the files when it updates QMM.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=
; {autopf} is %LOCALAPPDATA%\Programs for a per-user install. Browse installs into the folder picked, so its dialog offers
; Make New Folder (Inno hides that button while AppendDefaultDirName appends the app's folder; issue #128). The uninstaller
; removes QMM's items by name, so files already in a picked folder stay.
DefaultDirName={autopf}\{#AppName}
AppendDefaultDirName=no
UsePreviousAppDir=yes
DisableDirPage=no
DisableWelcomePage=no
DisableProgramGroupPage=yes
DisableReadyPage=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no
SetupIconFile={#IconFile}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#MainExe}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startmenuicon"; Description: "Create a &Start menu shortcut"; GroupDescription: "Shortcuts:"
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#MainExe}"; Tasks: startmenuicon
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#MainExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MainExe}"; Description: "Start {#AppName}"; Flags: nowait postinstall skipifsilent

; Velopack adds and replaces files after the install (an update swaps current\ and keeps packages\), so the uninstaller
; removes QMM's own items by name. Never the whole folder: a folder the user picked keeps anything else in it.
[UninstallDelete]
Type: filesandordirs; Name: "{app}\current"
Type: filesandordirs; Name: "{app}\packages"
Type: files; Name: "{app}\Update.exe"
Type: files; Name: "{app}\QMM.exe"
Type: files; Name: "{app}\.portable"
Type: files; Name: "{app}\Velopack.log"
Type: dirifempty; Name: "{app}"

[Code]
const
  // QMM's <AppData> (WindowsAppDataLocation); keep in step. A custom --app-data folder is never touched.
  DataDir = '{localappdata}\QuasimorphModManager';

// Whether a QMM process runs from the install folder (the stub or current\QMM.exe).
function IsQmmRunning(): Boolean;
var
  Locator, Service, Processes, Process: Variant;
  AppDir, ExePath: String;
  I: Integer;
begin
  Result := False;
  AppDir := AddBackslash(ExpandConstant('{app}'));
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ExecutablePath FROM Win32_Process WHERE Name = ''QMM.exe''');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      if not VarIsNull(Process.ExecutablePath) then
      begin
        ExePath := Process.ExecutablePath;
        if CompareText(Copy(ExePath, 1, Length(AppDir)), AppDir) = 0 then
        begin
          Result := True;
          Exit;
        end;
      end;
    end;
  except
    Log('Could not list running processes: ' + GetExceptionMessage);
  end;
end;

function InitializeUninstall(): Boolean;
begin
  Result := True;
  while IsQmmRunning() do
  begin
    if UninstallSilent() then
    begin
      Log('QMM is running; a silent uninstall stops here.');
      Result := False;
      Exit;
    end;
    if MsgBox('Quasimorph Mod Manager is running. Close it, then choose Retry.', mbError, MB_RETRYCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
  end;
end;

// Asked once, after the app's files are gone. The default answer keeps the data; a silent uninstall deletes it only
// with /DELETEDATA.
function ShouldDeleteData(Folder: String): Boolean;
begin
  if UninstallSilent() then
    Result := Pos('/DELETEDATA', Uppercase(GetCmdTail())) > 0
  else
    Result := MsgBox('Also delete Quasimorph Mod Manager''s data?' + #13#10#13#10 +
      'This deletes your settings, logs, mod lists, the downloaded SteamCMD, the Workshop browser''s sign-in and the ' +
      'trash folder with mods QMM moved there:' + #13#10 + Folder + #13#10#13#10 +
      'Your installed mods stay in the game folder. Choose No to keep the data for a later install.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Folder: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  Folder := ExpandConstant(DataDir);
  if not DirExists(Folder) then
    Exit;
  if ShouldDeleteData(Folder) then
  begin
    Log('Deleting QMM''s data: ' + Folder);
    if not DelTree(Folder, True, True, True) and not UninstallSilent() then
      MsgBox('Some of QMM''s data could not be deleted. You can delete it yourself:' + #13#10 + Folder, mbInformation, MB_OK);
  end
  else
    Log('Kept QMM''s data: ' + Folder);
end;
