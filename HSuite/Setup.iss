[Setup]
AppId=hamerstandr.HSuite
AppName=H Suite
AppVersion=1.2.{#Build}
DefaultDirName={localappdata}\Programs\H Suite
DefaultGroupName=H Suite
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=Center\icons\center.ico
OutputDir=..\installer
OutputBaseFilename=H-Suite-Setup
Compression=lzma2/fast
SolidCompression=yes
UninstallDisplayIcon={app}\Center\H.Center.exe
CloseApplications=yes

[Files]
Source: "..\bundle\Center\*"; DestDir: "{app}\Center"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Traffic\*"; DestDir: "{app}\Traffic"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Player\*"; DestDir: "{app}\Player"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Downloads\*"; DestDir: "{app}\Downloads"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Tasks\*"; DestDir: "{app}\Tasks"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\build.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bundle\AndroidPackage.txt"; DestDir: "{app}"; Flags: ignoreversion
#ifdef HSuiteAndroidIncluded
Source: "..\bundle\Android\H-Suite-Companion.apk"; DestDir: "{app}\Android"; Flags: ignoreversion
Source: "..\bundle\Android\H-Suite-Companion.apk.sha256"; DestDir: "{app}\Android"; Flags: ignoreversion
#endif

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut for H Suite"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Icons]
Name: "{userprograms}\H Suite\H Suite"; Filename: "{app}\Center\H.Center.exe"; IconFilename: "{app}\Center\icons\center.ico"
Name: "{userprograms}\H Suite\H.Focus"; Filename: "{app}\Center\H.Center.exe"; Parameters: "focus"; IconFilename: "{app}\Center\icons\focus.ico"
Name: "{userprograms}\H Suite\H.Notes"; Filename: "{app}\Center\H.Center.exe"; Parameters: "notes"; IconFilename: "{app}\Center\icons\notes.ico"
Name: "{userprograms}\H Suite\TrafficWatch"; Filename: "{app}\Traffic\TrafficWatch.exe"; WorkingDir: "{app}\Traffic"; IconFilename: "{app}\Center\icons\traffic.ico"
Name: "{userprograms}\H Suite\Music Player H"; Filename: "{app}\Player\MusicPlayerH.exe"; WorkingDir: "{app}\Player"; IconFilename: "{app}\Center\icons\player.ico"
Name: "{userprograms}\H Suite\DownloadManagerH"; Filename: "{app}\Downloads\DownloadManagerH.exe"; WorkingDir: "{app}\Downloads"; IconFilename: "{app}\Center\icons\downloads.ico"
Name: "{userprograms}\H Suite\ToDoHWork2"; Filename: "{app}\Tasks\ToDoHWork2.exe"; WorkingDir: "{app}\Tasks"; IconFilename: "{app}\Center\icons\tasks.ico"
Name: "{userprograms}\H Suite\H.Drop"; Filename: "{app}\Center\H.Center.exe"; Parameters: "drop"; IconFilename: "{app}\Center\icons\drop.ico"
Name: "{userprograms}\H Suite\H.Clipboard"; Filename: "{app}\Center\H.Center.exe"; Parameters: "clipboard"; IconFilename: "{app}\Center\icons\clipboard.ico"
Name: "{userprograms}\H Suite\H.Gallery"; Filename: "{app}\Center\H.Center.exe"; Parameters: "gallery"; IconFilename: "{app}\Center\icons\gallery.ico"
Name: "{userprograms}\H Suite\H.Remote"; Filename: "{app}\Center\H.Center.exe"; Parameters: "remote"; IconFilename: "{app}\Center\icons\remote.ico"
Name: "{userprograms}\H Suite\H.Storage"; Filename: "{app}\Center\H.Center.exe"; Parameters: "storage"; IconFilename: "{app}\Center\icons\storage.ico"
Name: "{userdesktop}\H Suite"; Filename: "{app}\Center\H.Center.exe"; IconFilename: "{app}\Center\icons\center.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\Center\H.Center.exe"; Parameters: "wizard"; Description: "Open H Suite and the step-by-step phone setup"; Flags: postinstall nowait skipifsilent

[Code]
var
  RequirementsPage: TWizardPage;
  RequirementsMemo: TNewMemo;
  DownloadButton, RecheckButton: TNewButton;

function NpcapInstalled(): Boolean;
begin
  Result := RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\npcap') and
    FileExists(ExpandConstant('{sys}\Npcap\wpcap.dll'));
end;

procedure UpdateRequirements();
var
  NpcapText, AndroidText: String;
begin
  if NpcapInstalled() then
    NpcapText := '[Detected] Npcap is installed (packet capture runtime test occurs in TrafficWatch).'
  else
    NpcapText := '[Optional] Npcap is not installed. TrafficWatch packet capture needs it. Other apps can be installed now.';
#ifdef HSuiteAndroidIncluded
  AndroidText := '[Ready] Signed Android companion: included and verified by this build.';
#else
  AndroidText := '[Not included] This is a Windows-only build. The Android installer is not available in the app.';
#endif
  RequirementsMemo.Text :=
    '[Ready] 64-bit Windows 10/11.' + #13#10 + #13#10 +
    '[Ready] The Windows apps include their .NET runtime; no separate .NET installer is needed.' + #13#10 + #13#10 +
    NpcapText + #13#10 + #13#10 + AndroidText + #13#10 + #13#10 +
    'Npcap is optional. Its free license does not allow redistribution. Download and install it from the official website, then click Recheck.';
end;

procedure OpenNpcap(Sender: TObject);
var
  ErrorCode: Integer;
begin
  if not ShellExec('open', 'https://npcap.com/#download', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode) then
    MsgBox('Could not open the official Npcap website: ' + SysErrorMessage(ErrorCode), mbError, MB_OK);
end;

procedure RecheckRequirements(Sender: TObject);
begin
  UpdateRequirements();
end;

procedure InitializeWizard();
begin
  RequirementsPage := CreateCustomPage(wpWelcome, 'Check prerequisites', 'Review the system and optional dependencies before installation.');
  RequirementsMemo := TNewMemo.Create(WizardForm);
  RequirementsMemo.Parent := RequirementsPage.Surface;
  RequirementsMemo.Left := 0;
  RequirementsMemo.Top := 0;
  RequirementsMemo.Width := RequirementsPage.SurfaceWidth;
  RequirementsMemo.Height := RequirementsPage.SurfaceHeight - ScaleY(40);
  RequirementsMemo.ReadOnly := True;
  RequirementsMemo.WordWrap := True;
  RequirementsMemo.ScrollBars := ssVertical;

  DownloadButton := TNewButton.Create(WizardForm);
  DownloadButton.Parent := RequirementsPage.Surface;
  DownloadButton.Left := 0;
  DownloadButton.Top := RequirementsMemo.Height + ScaleY(8);
  DownloadButton.Width := ScaleX(145);
  DownloadButton.Caption := 'Official Npcap download';
  DownloadButton.OnClick := @OpenNpcap;

  RecheckButton := TNewButton.Create(WizardForm);
  RecheckButton.Parent := RequirementsPage.Surface;
  RecheckButton.Left := DownloadButton.Width + ScaleX(10);
  RecheckButton.Top := DownloadButton.Top;
  RecheckButton.Width := ScaleX(100);
  RecheckButton.Caption := 'Recheck';
  RecheckButton.OnClick := @RecheckRequirements;
  UpdateRequirements();
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = RequirementsPage.ID then
    UpdateRequirements();
end;
