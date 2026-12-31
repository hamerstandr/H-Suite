# Read-only staging gate. Do not run the exe or consult installed browser registrations.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Downloads)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Downloads).Path
foreach($file in 'DownloadManagerH.exe','NativeHost/H.BrowserHost.exe','coreclr.dll','NativeHost/coreclr.dll'){
    if(!(Test-Path -LiteralPath (Join-Path $root $file) -PathType Leaf)){throw "Missing $file"}
}
$ext=Join-Path $root 'Extensions'
$names=@('Chrome','Edge','Firefox')
if(Compare-Object $names @(Get-ChildItem -LiteralPath $ext -Force -Name)){throw 'Unexpected browser connector folders'}
$files=@('background.js','bridge.js','panel.js','panel.css','panel.html','video-discovery.js','manifest.json','icon16.png','icon32.png','icon48.png','icon128.png','Vazirmatn-Regular.ttf','Vazirmatn-OFL.txt')
$source=Join-Path $PSScriptRoot '../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions'
foreach($browser in $names){
    $dir=Join-Path $ext $browser
    if(Compare-Object $files @(Get-ChildItem -LiteralPath $dir -Force -Name)){throw "Unexpected $browser assets"}
    foreach($file in $files){
        $variant=if($browser -eq 'Firefox' -and $file -eq 'manifest.json'){'Firefox'}else{'Chrome'}
        $expected=Get-FileHash -LiteralPath (Join-Path $source "$variant/$file")
        if((Get-FileHash -LiteralPath (Join-Path $dir $file)).Hash -ne $expected.Hash){throw "Stale $browser/$file"}
    }
    $manifest=Get-Content -LiteralPath (Join-Path $dir 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if($manifest.manifest_version -ne 3 -or $manifest.incognito -ne 'not_allowed'){throw "Invalid $browser manifest"}
    if($browser -eq 'Firefox'){
        if($manifest.browser_specific_settings.gecko.id -ne 'hsuite-download@hamerstandr.github.io' -or
           ($manifest.background.scripts -join ',') -ne 'bridge.js,background.js'){throw 'Unexpected Gecko registration'}
    }elseif($manifest.background.service_worker -ne 'background.js'){throw 'Missing Chromium service worker'}
}
Write-Output 'PASS self-contained Downloads and NativeHost, one connector, three stable paths, 39 verified assets (including local font and OFL notice)'
