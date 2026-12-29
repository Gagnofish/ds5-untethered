#define NamePreview "DS5 Untethered Feedback Preview"
#define ExePreview "DS5-Feedback-Preview.exe"
[Setup]
AppId={{41CA1E3D-DDE4-4E3C-A23C-F1155ADDA568}
AppName={#NamePreview}
AppVersion=0.2.9.68
AppPublisher=Gagnofish (unofficial preview)
AppPublisherURL=https://github.com/Gagnofish/ds5-untethered/tree/preview/feedback-68-win-x64
DefaultDirName={localappdata}\Programs\{#NamePreview}
DefaultGroupName={#NamePreview}
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
LicenseFile={#StagingDir}\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=DS5-Feedback-Preview-0.2.9-PR68-win-x64-Setup
SetupIconFile=..\..\src\Kopru.App\Assets\icon.ico
UninstallDisplayIcon={app}\{#ExePreview}
UninstallDisplayName={#NamePreview}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
AppMutex=DS5Untethered.Running
CloseApplications=no
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#StagingDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#NamePreview}"; Filename: "{app}\{#ExePreview}"
Name: "{autodesktop}\{#NamePreview}"; Filename: "{app}\{#ExePreview}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#ExePreview}"; Description: "{cm:LaunchProgram,{#NamePreview}}"; Flags: nowait postinstall skipifsilent

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\Kopru.App.exe')) or
     (FileExists(ExpandConstant('{app}\Kopru.App.dll')) and not FileExists(ExpandConstant('{app}\{#ExePreview}'))) then
    Result := 'This folder contains another DS5 Untethered installation. Choose a separate folder for the preview.';
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Key, Command: String;
begin
  if Step = usUninstall then begin
    Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
    if RegQueryStringValue(HKCU, Key, 'Untethered-FeedbackPreview', Command) then
      if Pos(Lowercase(ExpandConstant('{app}\{#ExePreview}')), Lowercase(Command)) > 0 then
        RegDeleteValue(HKCU, Key, 'Untethered-FeedbackPreview');
  end;
end;
