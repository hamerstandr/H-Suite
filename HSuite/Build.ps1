[CmdletBinding()]
param([string]$AndroidApk=$env:HSUITE_ANDROID_APK,[switch]$RequireAndroid,[switch]$SkipInstallTest,[string]$InnoCompiler=$env:HSUITE_INNO_COMPILER,[string]$BuildNumber=$env:GITHUB_RUN_NUMBER,[string]$BuildId=$env:GITHUB_RUN_ID,[switch]$UseLocalQaSigning)
$ErrorActionPreference='Stop'
if(!$PSBoundParameters.ContainsKey('BuildNumber') -and $env:GITHUB_REF_NAME -match '^v1\.2\.(\d+)$'){$BuildNumber=$Matches[1]}
if(!$PSBoundParameters.ContainsKey('BuildNumber') -and $env:GITHUB_REF_NAME -notmatch '^v1\.2\.(\d+)$'){$BuildNumber='20'}
if(!$BuildNumber){$BuildNumber='20'}
if(!$BuildId){$BuildId='0'}
if($BuildNumber -notmatch '^\d+$' -or $BuildId -notmatch '^\d+$'){throw 'Invalid build identifiers'}
if($RequireAndroid -and !$AndroidApk){throw 'Supply a locally signed companion via -AndroidApk for a complete release'}
$qaMarker=Join-Path $PWD 'installer/LOCAL-QA-UNTRUSTED-SIGNING.txt'
if(!$UseLocalQaSigning -and (Test-Path -LiteralPath $qaMarker)){throw 'Installer output belongs to local QA. Use a fresh release workspace.'}
$signTool=Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin\*\x64\signtool.exe' -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if($UseLocalQaSigning){
 if($env:GITHUB_ACTIONS -eq 'true' -or ($env:CI -and $env:CI -notin @('false','0'))){throw 'Local QA signing is prohibited in CI'}
 if($BuildId -ne '0' -or !$SkipInstallTest){throw 'Local QA signing requires -BuildId 0 and -SkipInstallTest'}
 if($env:HSUITE_SIGNING_THUMBPRINT){throw 'Local QA signing may not use any existing production signing identity'}
}
if(!$signTool -and !$UseLocalQaSigning){throw 'Windows SDK signing tools required; local QA only can opt in to -UseLocalQaSigning'}
$qaFallback=$UseLocalQaSigning -and !$signTool
if($qaFallback){
 . ./HSuite/LocalQaSigning.ps1
 Write-Warning 'LOCAL QA ONLY: Windows may report the self-issued certificate as untrusted. Do not publish, trust the certificate or bypass Windows security prompts.'
}

$targets = [ordered]@{
  Traffic='apps/TrafficWatch/TrafficWatch/TrafficWatch.csproj'
  Center='HSuite/Center/H.Center.csproj'
  Player='apps/music-player-H/MusicPlayerH/MusicPlayerH.csproj'
  Downloads='apps/DownloadManagerH/DownloadManagerH/DownloadManager/DownloadManager.csproj'
  Tasks='apps/ToDoHWork2/ToDoHWork2/ToDoHWork2.csproj'
  Calendar='HSuite/Calendar/H.Calendar.csproj'
}
# Only wipe the generated extension output, never a browser profile or installed app.
# Reused local build folders otherwise retain the retired extension files.
$extensionOutput=Join-Path (Get-Location).Path 'bundle\Downloads\Extensions'
if(Test-Path -LiteralPath $extensionOutput){
  $resolved=(Resolve-Path -LiteralPath $extensionOutput).Path
  if($resolved -ne $extensionOutput){throw 'Unexpected generated extension output path'}
  if((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Generated extension output is a reparse point'}
  Remove-Item -LiteralPath $resolved -Recurse -Force
}
foreach ($entry in $targets.GetEnumerator()) {
  dotnet publish $entry.Value -m:1 -c Release -r win-x64 --self-contained true -o "bundle/$($entry.Key)" -p:DebugType=None
  if ($LASTEXITCODE) {throw "Publish failed for $($entry.Key)"}
}
# Native Messaging is an explicit, per-browser user opt-in. Bundle a standalone stdio host, not a second GUI process.
dotnet publish -m:1 HSuite/BrowserHost/H.BrowserHost.csproj -c Release -r win-x64 --self-contained true -o "bundle/Downloads/NativeHost" -p:DebugType=None
if ($LASTEXITCODE) {throw 'Publish failed for BrowserHost'}
& ./HSuite/Test-DownloadBundle.ps1 -Downloads (Join-Path $PWD 'bundle/Downloads')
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
if($UseLocalQaSigning){Set-Content -LiteralPath $qaMarker 'LOCAL QA ONLY. Self-issued certificate is not trusted. Do not publish or add trust. Windows security prompts must be respected.'}
if ($env:HSUITE_SIGNING_THUMBPRINT) {
 $thumb=$env:HSUITE_SIGNING_THUMBPRINT
 $cert=Get-Item "Cert:\CurrentUser\My\$thumb"
 Export-Certificate -Cert $cert -FilePath installer/H-Suite.cer | Out-Null
} else {
 $thumb=& ./HSuite/New-SigningFiles.ps1 -OutputDirectory (Join-Path $PWD 'installer') -Temporary -LocalQa:$UseLocalQaSigning
 $cert=Get-Item "Cert:\CurrentUser\My\$thumb"
}
$signedHashes=@{}
function Set-SuiteSignature([string]$File){
 if($qaFallback){
   $qa=Set-LocalQaSignature -File $File -Certificate $cert
   $signedHashes[$File]=$qa.Sha256
   Write-Output "QA_SIGNED: $File SHA256=$($qa.Sha256) Trust=$($qa.TrustStatus)"
 } else{
   & $signTool.FullName sign /fd SHA256 /sha1 $thumb /s My $File
   if($LASTEXITCODE){throw "Sign failed: $File"}
 }
}
try {

foreach($entry in 'Center\H.Center.exe','Traffic\TrafficWatch.exe','Player\MusicPlayerH.exe','Downloads\DownloadManagerH.exe','Downloads\NativeHost\H.BrowserHost.exe','Tasks\ToDoHWork2.exe','Calendar\H.Calendar.exe'){
 Set-SuiteSignature "bundle\$entry"
}
if($qaFallback){foreach($file in $signedHashes.Keys){Assert-LocalQaSignature -File $file -Certificate $cert -ExpectedSha256 $signedHashes[$file] | Out-Null}}
Set-Content bundle/build.txt $BuildId
$compiler = $InnoCompiler
if(!$compiler){
 $compiler="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
 if (!(Test-Path $compiler)) { choco install innosetup -y --no-progress }
}
if(!(Test-Path -LiteralPath $compiler -PathType Leaf)){throw 'Inno Setup compiler required; use -InnoCompiler for verified portable tools'}
$productionFlags=@()
if(!$UseLocalQaSigning -and $env:HSUITE_SIGNING_THUMBPRINT){
 $leaf=$cert.GetCertHashString([System.Security.Cryptography.HashAlgorithmName]::SHA256)
 if($env:HSuitePublisherSHA256 -ne $leaf){throw 'Expected a reviewed HSuitePublisherSHA256 pin matching the signing certificate'}
 [xml]$centerProject=Get-Content -LiteralPath 'HSuite/Center/H.Center.csproj' -Raw
 $centerVersion=[string]$centerProject.Project.PropertyGroup.Version
 if($centerVersion -ne "1.2.$BuildNumber"){throw 'Installer and Center versions must match'}
 $productionFlags=@('/DHSuiteProduction')
}
if($androidFlag -eq '1'){& $compiler @productionFlags "/DBuild=$BuildNumber" "/DHSuiteAndroidIncluded" HSuite/Setup.iss}
else{& $compiler @productionFlags "/DBuild=$BuildNumber" HSuite/Setup.iss}
if ($LASTEXITCODE) {throw 'Inno Setup failed'}
$setup=(Resolve-Path installer/H-Suite-Setup.exe).Path
Set-SuiteSignature $setup
if($productionFlags.Count){
 $verified=Get-AuthenticodeSignature -LiteralPath $setup
 if($verified.Status -ne 'Valid' -or $verified.SignatureType -ne 'Authenticode' -or
    $verified.SignerCertificate.Subject -eq $verified.SignerCertificate.Issuer -or
    $verified.SignerCertificate.GetCertHashString([System.Security.Cryptography.HashAlgorithmName]::SHA256) -ne $leaf){
    throw 'Public installer requires a trusted pinned Authenticode signer'
 }
}
if($qaFallback){Assert-LocalQaSignature -File $setup -Certificate $cert -ExpectedSha256 $signedHashes[$setup] | Out-Null}
$key=[System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
$stream=[System.IO.File]::OpenRead($setup)
try{
 $signature=$key.SignData($stream,[System.Security.Cryptography.HashAlgorithmName]::SHA256,[System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
 [System.IO.File]::WriteAllBytes((Join-Path $PWD 'installer/H-Suite-Setup.sig'),$signature)
}finally{$stream.Dispose();$key.Dispose()}
if($qaFallback){Assert-LocalQaSignature -File $setup -Certificate $cert -ExpectedSha256 $signedHashes[$setup] | Out-Null}
}finally{
 if (!$env:HSUITE_SIGNING_THUMBPRINT -and $thumb) {Remove-Item "Cert:\CurrentUser\My\$thumb" -DeleteKey}
}
Copy-Item HSuite/Install-HSuite.ps1,HSuite/Test-Laptop.ps1 installer
$hash=(Get-FileHash $setup).Hash
Write-Output "INSTALLER_SHA256=$hash"
Set-Content installer/SHA256.txt $hash
if(!$SkipInstallTest){
& ./installer/Install-HSuite.ps1 -ExpectedSha256 $hash -TestWindows
$dir="$env:LOCALAPPDATA\Programs\H Suite"
foreach ($path in 'Center\H.Center.exe','Traffic\TrafficWatch.exe','Player\MusicPlayerH.exe','Downloads\DownloadManagerH.exe','Downloads\NativeHost\H.BrowserHost.exe','Tasks\ToDoHWork2.exe','Calendar\H.Calendar.exe','Player\mobile.html','Center\icons\center.ico','AndroidPackage.txt') {
 if (!(Test-Path "$dir\$path")) {throw "Missing $path"}
}
if($androidFlag -eq '1'){
 $installed=Join-Path $dir 'Android\H-Suite-Companion.apk'
 if(!(Test-Path $installed) -or (Get-FileHash $installed).Hash -ne (Get-FileHash bundle/Android/H-Suite-Companion.apk).Hash){throw 'Installed Android bundle mismatch'}
}
}
Get-FileHash installer/H-Suite-Setup.exe | Format-List
