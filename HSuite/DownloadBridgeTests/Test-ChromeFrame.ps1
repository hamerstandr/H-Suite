# Optional integration check. The Chrome API boundary is simulated, not registered.
[CmdletBinding()]
param(
    [string]$Chrome = "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    [string]$Dotnet = 'dotnet',
    [Parameter(Mandatory)][string]$TestAssembly
)
$ErrorActionPreference = 'Stop'
$assembly = (Resolve-Path -LiteralPath $TestAssembly).Path
$qa = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("hsuite-chrome-" + [guid]::NewGuid().ToString("N")))
$bridge = Join-Path $PSScriptRoot '../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions/Chrome/bridge.js'
Copy-Item -LiteralPath $bridge,(Join-Path $PSScriptRoot 'ChromeFixture.html') -Destination $qa.FullName
$uri = [Uri]::new((Join-Path $qa.FullName 'ChromeFixture.html')).AbsoluteUri
$previousFrame = $env:HSUITE_QA_FRAME
$previousImages = $env:HSUITE_QA_IMAGES
try {
    $html = & $Chrome --headless --dump-dom "--user-data-dir=$($qa.FullName)\profile" --no-first-run --no-default-browser-check --disable-background-networking --disable-sync --disable-extensions $uri | Out-String
    if ($LASTEXITCODE -ne 0 -or $html -notmatch '<output id="frame">([^<]+)</output>') { throw 'Chrome fixture failed' }
    $payload = $Matches[1]
    if ($payload -cne '{"version":1,"action":"review","urls":["https://example.com/qa-redirect.zip"]}') {
        throw 'Unexpected browser request'
    }
    $env:HSUITE_QA_FRAME = $payload
    $env:HSUITE_QA_IMAGES = Join-Path $qa.FullName 'images'
    & $Dotnet $assembly
    if ($LASTEXITCODE) { throw 'Desktop integration failed' }
    Write-Output "QA output $($qa.FullName)"
}
finally {
    $env:HSUITE_QA_FRAME = $previousFrame
    $env:HSUITE_QA_IMAGES = $previousImages
}
