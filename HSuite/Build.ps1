[CmdletBinding()]
param([string]$AndroidApk=$env:HSUITE_ANDROID_APK,[switch]$RequireAndroid,[switch]$SkipInstallTest,[string]$InnoCompiler=$env:HSUITE_INNO_COMPILER,[string]$BuildNumber=$env:GITHUB_RUN_NUMBER,[string]$BuildId=$env:GITHUB_RUN_ID)
$ErrorActionPreference='Stop'
if(!$BuildNumber){$BuildNumber='0'}
if(!$BuildId){$BuildId='0'}
if($BuildNumber -notmatch '^\d+$' -or $BuildId -notmatch '^\d+$'){throw 'Invalid build identifiers'}
if($RequireAndroid -and !$AndroidApk){throw 'Supply a locally signed companion via -AndroidApk for a complete release'}
$targets = [ordered]@{
  Traffic='apps/TrafficWatch/TrafficWatch/TrafficWatch.csproj'
  Center='HSuite/Center/H.Center.csproj'
  Player='apps/music-player-H/MusicPlayerH/MusicPlayerH.csproj'
  Downloads='apps/DownloadManagerH/DownloadManagerH/DownloadManager/DownloadManager.csproj'
  Tasks='apps/ToDoHWork2/ToDoHWork2/ToDoHWork2.csproj'
}
foreach ($entry in $targets.GetEnumerator()) {
  dotnet publish $entry.Value -c Release -r win-x64 --self-contained true -o "bundle/$($entry.Key)" -p:DebugType=None
  if ($LASTEXITCODE) {throw "Publish failed for $($entry.Key)"}
}
# The APK must be supplied by the release owner. No signing key is exported to CI.
$androidFlag='0'
if($AndroidApk){
 & ./HSuite/Prepare-AndroidPackage.ps1 -Apk $AndroidApk -Bundle (Join-Path $PWD 'bundle')
 if(!$?){throw 'Android bundle preparation failed'}
 $androidFlag='1'
} else {
 Write-Warning 'Windows-only build: no signed Android package was supplied. APK export will be unavailable.'
}
Set-Content -LiteralPath bundle/AndroidPackage.txt -Value $(if($androidFlag -eq '1'){'included'}else{'none'}) -Encoding ascii
New-Item -ItemType Directory -Force installer | Out-Null
$signTool=Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin\*\x64\signtool.exe' | Sort-Object FullName -Descending | Select-Object -First 1
if(!$signTool){throw 'Windows SDK signing tools required'}
if ($env:HSUITE_SIGNING_THUMBPRINT) {
 $thumb=$env:HSUITE_SIGNING_THUMBPRINT
 $cert=Get-Item "Cert:\CurrentUser\My\$thumb"
 Export-Certificate -Cert $cert -FilePath installer/H-Suite.cer | Out-Null
} else {
 $thumb=& ./HSuite/New-SigningFiles.ps1 -OutputDirectory (Join-Path $PWD 'installer') -Temporary
 $cert=Get-Item "Cert:\CurrentUser\My\$thumb"
}
function Set-SuiteSignature([string]$File){
 & $signTool.FullName sign /fd SHA256 /sha1 $thumb /s My $File
 if($LASTEXITCODE){throw "Sign failed: $File"}
}
foreach($entry in 'Center\H.Center.exe','Traffic\TrafficWatch.exe','Player\MusicPlayerH.exe','Downloads\DownloadManagerH.exe','Tasks\ToDoHWork2.exe'){
 Set-SuiteSignature "bundle\$entry"
}
Set-Content bundle/build.txt $BuildId
$compiler = $InnoCompiler
if(!$compiler){
 $compiler="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
 if (!(Test-Path $compiler)) { choco install innosetup -y --no-progress }
}
if(!(Test-Path -LiteralPath $compiler -PathType Leaf)){throw 'Inno Setup compiler required; use -InnoCompiler for verified portable tools'}
if($androidFlag -eq '1'){& $compiler "/DBuild=$BuildNumber" "/DHSuiteAndroidIncluded" HSuite/Setup.iss}
else{& $compiler "/DBuild=$BuildNumber" HSuite/Setup.iss}
if ($LASTEXITCODE) {throw 'Inno Setup failed'}
$setup=(Resolve-Path installer/H-Suite-Setup.exe).Path
Set-SuiteSignature $setup
$key=[System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
$stream=[System.IO.File]::OpenRead($setup)
try{
 $signature=$key.SignData($stream,[System.Security.Cryptography.HashAlgorithmName]::SHA256,[System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
 [System.IO.File]::WriteAllBytes((Join-Path $PWD 'installer/H-Suite-Setup.sig'),$signature)
}finally{$stream.Dispose();$key.Dispose()}
if (!$env:HSUITE_SIGNING_THUMBPRINT) {Remove-Item "Cert:\CurrentUser\My\$thumb" -DeleteKey}
Copy-Item HSuite/Install-HSuite.ps1,HSuite/Test-Laptop.ps1 installer
$hash=(Get-FileHash $setup).Hash
Write-Output "INSTALLER_SHA256=$hash"
Set-Content installer/SHA256.txt $hash
if(!$SkipInstallTest){
& ./installer/Install-HSuite.ps1 -ExpectedSha256 $hash -TestWindows
$dir="$env:LOCALAPPDATA\Programs\H Suite"
foreach ($path in 'Center\H.Center.exe','Traffic\TrafficWatch.exe','Player\MusicPlayerH.exe','Downloads\DownloadManagerH.exe','Tasks\ToDoHWork2.exe','Player\mobile.html','Center\icons\center.ico','AndroidPackage.txt') {
 if (!(Test-Path "$dir\$path")) {throw "Missing $path"}
}
if($androidFlag -eq '1'){
 $installed=Join-Path $dir 'Android\H-Suite-Companion.apk'
 if(!(Test-Path $installed) -or (Get-FileHash $installed).Hash -ne (Get-FileHash bundle/Android/H-Suite-Companion.apk).Hash){throw 'Installed Android bundle mismatch'}
}
}
Get-FileHash installer/H-Suite-Setup.exe | Format-List

