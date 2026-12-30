param([Parameter(Mandatory=$true)][string]$ResourceFile)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot/../../TrafficWatch"
$source = Get-Content "$root/Control/TrayIcon.cs" -Raw
$match = [regex]::Match($source, 'pack://application:,,,/TrafficWatch;component/([^"]+\.ico)')
if (!$match.Success) { throw 'Tray icon pack URI unavailable' }
$key = $match.Groups[1].Value.ToLowerInvariant()
$reader = [System.Resources.ResourceReader]::new((Resolve-Path $ResourceFile).Path)
try {
    $items = $reader.GetEnumerator()
    $found = $false
    while ($items.MoveNext()) {
        if ($items.Key -eq $key) {
            $found = $true
            if ($items.Value.Length -le 0) { throw 'Tray icon is empty' }
            break
        }
    }
    if (!$found) { throw "Tray icon resource absent from compiled Release WPF resources: $key" }
    "PASS compiled Release tray pack resource: $key"
} finally { $reader.Dispose() }