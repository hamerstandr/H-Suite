[CmdletBinding()]
param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$output=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $output){throw 'Use a new empty QA output path'}
[void](New-Item -ItemType Directory -Path $output)
Push-Location $root
try {
    dotnet pack HSuite/H.Core/H.Core.csproj -c Release -o $output
    if($LASTEXITCODE){throw 'Core pack failed'}
    dotnet pack HSuite/H.UI/H.UI.csproj -c Release -o $output
    if($LASTEXITCODE){throw 'UI pack failed'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $ids=@('hamerstandr.HSuite.Core','hamerstandr.HSuite.UI')
    if(@(Get-ChildItem -LiteralPath $output -File).Count -ne 2){throw 'Unexpected output files'}
    foreach($id in $ids){
        $short=$id.Split('.')[-1]
        $path=Join-Path $output "$id.1.2.10.nupkg"
        $archive=[IO.Compression.ZipFile]::OpenRead($path)
        try{
            $allowed=@('_rels/.rels',"$id.nuspec",'PACKAGE.md',"lib/net10.0-windows7.0/H.$short.dll",'[Content_Types].xml','package/services/metadata/core-properties/nuget.psmdcp')
            $actual=@($archive.Entries|ForEach-Object FullName)
            if(Compare-Object $actual $allowed -CaseSensitive){throw "Unexpected content in $id"}
            $reader=[IO.StreamReader]::new($archive.GetEntry("$id.nuspec").Open())
            try{[xml]$spec=$reader.ReadToEnd()}finally{$reader.Dispose()}
            $m=$spec.package.metadata
            if($m.id -cne $id -or $m.version -ne '1.2.10' -or $m.repository.url -ne 'https://github.com/hamerstandr/H-Suite'){throw 'Unexpected package identity'}
            $deps=@($m.dependencies.group.dependency | Where-Object { $_ })
            if($short -eq 'UI'){
                if($deps.Count -ne 1 -or $deps[0].id -ne $ids[0] -or $deps[0].version -ne '1.2.10'){throw 'Unexpected UI dependency'}
            }elseif($deps.Count -ne 0){throw 'Unexpected Core dependency'}
        }finally{$archive.Dispose()}
    }
    # Fresh package cache & source: cannot accidentally test a referenced project or public feed.
    $consumer=Join-Path ([IO.Path]::GetTempPath()) ("hsuite-package-consumer-"+[Guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $consumer)
    $cache=Join-Path $consumer 'packages'
    $project=Join-Path $consumer 'Consumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><OutputType>Exe</OutputType><UseWPF>true</UseWPF></PropertyGroup>
  <ItemGroup><PackageReference Include="hamerstandr.HSuite.UI" Version="[1.2.10]"/></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
    @"
using H.Core;
using H.UI;
using System;
if (!Bus.Valid(true, 1) || Bus.Valid(false, 1)) throw new Exception("Core contract failed");
foreach (var dark in new[] {true,false})
foreach (var violet in new[] {true,false})
    if (!Glass.Surface(dark,violet).IsFrozen) throw new Exception("UI contract failed");
Console.WriteLine("Local NuGet consumer: transitive Core and four UI surface checks passed.");
"@ | Set-Content -LiteralPath (Join-Path $consumer 'Program.cs') -Encoding utf8
    dotnet restore $project --source $output --packages $cache -p:NuGetAudit=false
    if($LASTEXITCODE){throw 'Package-only restore failed'}
    $assets=Get-Content -LiteralPath (Join-Path $consumer 'obj/project.assets.json') -Raw | ConvertFrom-Json
    $resolved=@($assets.libraries.PSObject.Properties.Name)
    if(Compare-Object $resolved @('hamerstandr.HSuite.Core/1.2.10','hamerstandr.HSuite.UI/1.2.10')){throw 'Wrong dependency resolution'}
    dotnet run --project $project -c Release --no-restore
    if($LASTEXITCODE){throw 'Consumer build/run failed'}
    Write-Output 'Both exact archive allowlists, metadata checks, and package-only consumer passed.'
}finally{Pop-Location}
