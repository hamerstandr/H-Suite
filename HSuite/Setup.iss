[Setup]
AppId=hamerstandr.HSuite
AppName=H Suite
AppVersion=1.2.{#Build}
VersionInfoVersion=1.2.{#Build}.0
VersionInfoProductName=H Suite
#ifdef HSuiteProduction
VersionInfoDescription=H Suite Windows x64 Installer
#else
VersionInfoDescription=H Suite QA Only
#endif
RestartApplications=no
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
WizardImageFile=WizardAssets\suite-welcome.bmp
WizardSmallImageFile=WizardAssets\suite-small.bmp
SetupIconFile=Center\icons\center.ico
OutputDir=..\installer
OutputBaseFilename=H-Suite-Setup
Compression=lzma2/fast
SolidCompression=yes
UninstallDisplayIcon={app}\Center\H.Center.exe
CloseApplications=yes
ShowLanguageDialog=no
LanguageDetectionMethod=none

[Languages]
Name: "fa"; MessagesFile: "Languages\Farsi.isl"

[InstallDelete]
; Only retired add-ons inside the application install directory. No browser profiles.
Type: filesandordirs; Name: "{app}\Downloads\Extensions\HSuiteChrome"
Type: files; Name: "{app}\Downloads\Extensions\Chrome.zip"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\content.js"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\options.html"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\options.js"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\popup.html"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\popup.js"
Type: files; Name: "{app}\Downloads\Extensions\Chrome\test-connection.html"
Type: filesandordirs; Name: "{app}\Downloads\Extensions\HSuiteEdge"
Type: files; Name: "{app}\Downloads\Extensions\Edge.zip"
Type: files; Name: "{app}\Downloads\Extensions\Edge\content.js"
Type: files; Name: "{app}\Downloads\Extensions\Edge\options.html"
Type: files; Name: "{app}\Downloads\Extensions\Edge\options.js"
Type: files; Name: "{app}\Downloads\Extensions\Edge\popup.html"
Type: files; Name: "{app}\Downloads\Extensions\Edge\popup.js"
Type: files; Name: "{app}\Downloads\Extensions\Edge\test-connection.html"
Type: filesandordirs; Name: "{app}\Downloads\Extensions\HSuiteFirefox"
Type: files; Name: "{app}\Downloads\Extensions\Firefox.zip"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\content.js"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\options.html"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\options.js"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\popup.html"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\popup.js"
Type: files; Name: "{app}\Downloads\Extensions\Firefox\test-connection.html"
Type: filesandordirs; Name: "{app}\Downloads\Extensions\IDMEdgeExt"

[Files]
Source: "..\bundle\Center\*"; DestDir: "{app}\Center"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Traffic\*"; DestDir: "{app}\Traffic"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Player\*"; Excludes: "\libvlc\win-arm64\*,\libvlc\win-x86\*"; DestDir: "{app}\Player"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Downloads\*"; DestDir: "{app}\Downloads"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Tasks\*"; DestDir: "{app}\Tasks"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\Calendar\*"; DestDir: "{app}\Calendar"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\bundle\build.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bundle\AndroidPackage.txt"; DestDir: "{app}"; Flags: ignoreversion
#ifdef HSuiteAndroidIncluded
Source: "..\bundle\Android\H-Suite-Companion.apk"; DestDir: "{app}\Android"; Flags: ignoreversion
Source: "..\bundle\Android\H-Suite-Companion.apk.sha256"; DestDir: "{app}\Android"; Flags: ignoreversion
#endif

[Tasks]
Name: "desktopicon"; Description: "ایجاد میان‌بر H Suite روی دسکتاپ"; GroupDescription: "میان‌برها:"; Flags: unchecked

[Icons]
Name: "{userprograms}\H Suite\H Suite"; Filename: "{app}\Center\H.Center.exe"; IconFilename: "{app}\Center\icons\center.ico"
Name: "{userprograms}\H Suite\H.Focus"; Filename: "{app}\Center\H.Center.exe"; Parameters: "focus"; IconFilename: "{app}\Center\icons\focus.ico"
Name: "{userprograms}\H Suite\H.Notes"; Filename: "{app}\Center\H.Center.exe"; Parameters: "notes"; IconFilename: "{app}\Center\icons\notes.ico"
Name: "{userprograms}\H Suite\TrafficWatch"; Filename: "{app}\Traffic\TrafficWatch.exe"; WorkingDir: "{app}\Traffic"; IconFilename: "{app}\Center\icons\traffic.ico"
Name: "{userprograms}\H Suite\Music Player H"; Filename: "{app}\Player\MusicPlayerH.exe"; WorkingDir: "{app}\Player"; IconFilename: "{app}\Center\icons\player.ico"
Name: "{userprograms}\H Suite\DownloadManagerH"; Filename: "{app}\Downloads\DownloadManagerH.exe"; WorkingDir: "{app}\Downloads"; IconFilename: "{app}\Center\icons\downloads.ico"
Name: "{userprograms}\H Suite\ToDoHWork2"; Filename: "{app}\Tasks\ToDoHWork2.exe"; WorkingDir: "{app}\Tasks"; IconFilename: "{app}\Center\icons\tasks.ico"
Name: "{userprograms}\H Suite\H.Calendar"; Filename: "{app}\Calendar\H.Calendar.exe"; WorkingDir: "{app}\Calendar"; IconFilename: "{app}\Center\icons\calendar.ico"
Name: "{userprograms}\H Suite\H.Drop"; Filename: "{app}\Center\H.Center.exe"; Parameters: "drop"; IconFilename: "{app}\Center\icons\drop.ico"
Name: "{userprograms}\H Suite\H.Clipboard"; Filename: "{app}\Center\H.Center.exe"; Parameters: "clipboard"; IconFilename: "{app}\Center\icons\clipboard.ico"
Name: "{userprograms}\H Suite\H.Gallery"; Filename: "{app}\Center\H.Center.exe"; Parameters: "gallery"; IconFilename: "{app}\Center\icons\gallery.ico"
Name: "{userprograms}\H Suite\H.Remote"; Filename: "{app}\Center\H.Center.exe"; Parameters: "remote"; IconFilename: "{app}\Center\icons\remote.ico"
Name: "{userprograms}\H Suite\H.Storage"; Filename: "{app}\Center\H.Center.exe"; Parameters: "storage"; IconFilename: "{app}\Center\icons\storage.ico"
Name: "{userdesktop}\H Suite"; Filename: "{app}\Center\H.Center.exe"; IconFilename: "{app}\Center\icons\center.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\Center\H.Center.exe"; Description: "باز کردن استودیو"; Flags: postinstall nowait skipifsilent; Check: IsSuiteUpdate
Filename: "{app}\Center\H.Center.exe"; Parameters: "wizard"; Check: not IsSuiteUpdate; Description: "باز کردن H Suite و راه‌اندازی مرحله‌ای گوشی"; Flags: postinstall nowait skipifsilent

[UninstallRun]
; Remove only this installation's own native-host registry mappings; do not touch browser profiles.
Filename: "{app}\Downloads\NativeHost\H.BrowserHost.exe"; Parameters: "--unregister-owned"; Flags: runhidden waituntilterminated; RunOnceId: "HSuiteNativeHostCleanup"

[Code]
function IsSuiteUpdate(): Boolean;
var I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), '/HSUITEUPDATE') = 0 then Result := True;
end;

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
    NpcapText := '[آماده] Npcap نصب است؛ آزمون دریافت بسته‌ها در TrafficWatch انجام می‌شود.'
  else
    NpcapText := '[اختیاری] Npcap نصب نیست. برای دریافت بسته‌های شبکه در TrafficWatch به آن نیاز است؛ دیگر برنامه‌ها قابل نصب‌اند.';
#ifdef HSuiteAndroidIncluded
  AndroidText := '[آماده] نسخهٔ امضاشدهٔ همراه اندروید در این بسته وجود دارد و بررسی شده است.';
#else
  AndroidText := '[موجود نیست] این بسته فقط ویندوز است و فایل نصب اندروید در برنامه موجود نیست.';
#endif
  RequirementsMemo.Text :=
    '[آماده] ویندوز ۱۰ یا ۱۱ با معماری ۶۴ بیت.' + #13#10 + #13#10 +
    '[آماده] برنامه‌ها محیط اجرایی .NET را همراه دارند و به نصب جداگانه آن نیاز نیست.' + #13#10 + #13#10 +
    NpcapText + #13#10 + #13#10 + AndroidText + #13#10 + #13#10 +
    'Npcap اختیاری است. مجوز رایگان آن اجازه بازتوزیع نمی‌دهد. از وب‌سایت رسمی دریافت و نصب کنید، سپس بررسی دوباره را بزنید.';
end;

procedure OpenNpcap(Sender: TObject);
var
  ErrorCode: Integer;
begin
  if not ShellExec('open', 'https://npcap.com/#download', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode) then
    MsgBox('باز کردن وب‌سایت رسمی Npcap ممکن نشد: ' + SysErrorMessage(ErrorCode), mbError, MB_OK);
end;

procedure RecheckRequirements(Sender: TObject);
begin
  UpdateRequirements();
end;

procedure InitializeWizard();
begin
  RequirementsPage := CreateCustomPage(wpWelcome, 'بررسی پیش‌نیازها', 'قبل از نصب، وضعیت ویندوز و پیش‌نیازهای اختیاری را بررسی کنید.');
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
  DownloadButton.Caption := 'دریافت رسمی Npcap';
  DownloadButton.OnClick := @OpenNpcap;

  RecheckButton := TNewButton.Create(WizardForm);
  RecheckButton.Parent := RequirementsPage.Surface;
  RecheckButton.Left := DownloadButton.Width + ScaleX(10);
  RecheckButton.Top := DownloadButton.Top;
  RecheckButton.Width := ScaleX(100);
  RecheckButton.Caption := 'بررسی دوباره';
  RecheckButton.OnClick := @RecheckRequirements;
  UpdateRequirements();
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = RequirementsPage.ID then
    UpdateRequirements();
end;
