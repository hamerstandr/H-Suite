[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$Apk,
 [Parameter(Mandatory)][string]$Bundle,
 [string]$Sdk = $env:ANDROID_SDK_ROOT
)
$ErrorActionPreference='Stop'
if(!$Sdk){$Sdk=$env:ANDROID_HOME}
if(!$Sdk){throw 'Set ANDROID_SDK_ROOT (or -Sdk) to verify Android package'}
$apksigner=Join-Path $Sdk 'build-tools\36.0.0\apksigner.bat'
$aapt=Join-Path $Sdk 'build-tools\36.0.0\aapt.exe'
if(!(Test-Path $apksigner) -or !(Test-Path $aapt)){throw 'Android SDK build-tools 36.0.0 is required'}
if(!(Test-Path -LiteralPath $Apk -PathType Leaf)){throw 'Android package missing'}
# Published certificate fingerprint (not a private key). Keep update lineage intact.
$expectedSigner='67aaf28a5c19b26933a49c4e9ed0a7ba26a6a64b639746b43ac13d32901dea7f'
function Assert-AndroidPackage([string]$File){
$verify=& $apksigner verify --verbose --print-certs $File
if($LASTEXITCODE){throw 'APK signature verification failed'}
$signers=@($verify | Select-String '^Signer #\d+ certificate SHA-256 digest:\s*([0-9a-fA-F]{64})\s*$')
if($signers.Count -ne 1 -or $signers[0].Matches[0].Groups[1].Value -ne $expectedSigner){throw 'Unexpected Android signer'}
if(!($verify | Select-String 'Verified using v2 scheme.*: true') -and !($verify | Select-String 'Verified using v3 scheme.*: true')){throw 'APK v2/v3 signature required'}
$info=& $aapt dump badging $File
if($LASTEXITCODE -or !($info | Select-String "^package: name='ir\.hsuite\.companion'")){throw 'Unexpected Android package name'}
return $info
}
$info=Assert-AndroidPackage $Apk
$android=Join-Path $Bundle 'Android'
New-Item -ItemType Directory -Force $android | Out-Null
$out=Join-Path $android 'H-Suite-Companion.apk'
if([IO.Path]::GetFullPath($Apk) -ne [IO.Path]::GetFullPath($out)){Copy-Item -LiteralPath $Apk -Destination $out -Force}
$info=Assert-AndroidPackage $out
$hash=(Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash
Set-Content -LiteralPath "$out.sha256" -Value $hash -Encoding ascii
Write-Output ("Verified Android package: "+($info | Select-String "^package:").Line)
Write-Output "ANDROID_PACKAGE_SHA256=$hash"
