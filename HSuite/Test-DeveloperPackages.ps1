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
        $path=Join-Path $output "$id.1.2.20.nupkg"
        $archive=[IO.Compression.ZipFile]::OpenRead($path)
        try{
            $allowed=@('_rels/.rels',"$id.nuspec",'PACKAGE.md',"lib/net10.0-windows7.0/H.$short.dll",'[Content_Types].xml','package/services/metadata/core-properties/nuget.psmdcp')
            if($short -eq 'UI'){$allowed += 'licenses/Vazirmatn-OFL.txt'}
            $actual=@($archive.Entries|ForEach-Object FullName)
            if(Compare-Object $actual $allowed -CaseSensitive){throw "Unexpected content in $id"}
            if($short -eq 'UI'){
                $licenseEntry=$archive.GetEntry('licenses/Vazirmatn-OFL.txt')
                $licenseStream=$licenseEntry.Open()
                try{$licenseBytes=[IO.MemoryStream]::new(); $licenseStream.CopyTo($licenseBytes); $licenseHash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($licenseBytes.ToArray())); $licenseBytes.Dispose()}finally{$licenseStream.Dispose()}
                if($licenseHash -ne (Get-FileHash 'HSuite/H.UI/Fonts/OFL.txt' -Algorithm SHA256).Hash){throw 'Bundled font license mismatch'}
            }
            $reader=[IO.StreamReader]::new($archive.GetEntry("$id.nuspec").Open())
            try{[xml]$spec=$reader.ReadToEnd()}finally{$reader.Dispose()}
            $m=$spec.package.metadata
            if($m.id -cne $id -or $m.version -ne '1.2.20' -or $m.repository.url -ne 'https://github.com/hamerstandr/H-Suite'){throw 'Unexpected package identity'}
            $deps=@($m.dependencies.group.dependency | Where-Object { $_ })
            if($short -eq 'UI'){
                if($deps.Count -ne 1 -or $deps[0].id -ne $ids[0] -or $deps[0].version -ne '1.2.20'){throw 'Unexpected UI dependency'}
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
  <ItemGroup><PackageReference Include="hamerstandr.HSuite.UI" Version="[1.2.20]"/></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
    @"
using H.Core;
using H.UI;
using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
internal static class Program
{
    [STAThread]
    public static void Main()
    {
        if (!Bus.Valid(true, 1) || Bus.Valid(false, 1)) throw new Exception("Core contract failed");
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var resources=new ResourceDictionary { Source=new Uri(SuiteControls.DictionaryUri) };
        app.Resources.MergedDictionaries.Add(resources);
        foreach (var dark in new[] {true,false})
        {
            SuiteControls.ApplyPalette(app.Resources,dark);
            if(app.Resources["SuiteTabInk"] is not SolidColorBrush || app.Resources["SuiteScrollThumb"] is not SolidColorBrush)
                throw new Exception("Shared control palette failed");
            foreach (var violet in new[] {true,false})
                if (!Glass.Surface(dark,violet).IsFrozen) throw new Exception("UI contract failed");
        }
        var style=(Style)resources["SuiteTabItemStyle"];
        var family=(FontFamily)style.Setters.OfType<Setter>().Single(v=>v.Property==Control.FontFamilyProperty).Value;
        var text=new FormattedText("گ",CultureInfo.GetCultureInfo("fa-IR"),FlowDirection.RightToLeft,new Typeface(family,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),16,Brushes.Black,1.0);
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open())dc.DrawText(text,new Point());
        static System.Collections.Generic.IEnumerable<GlyphRunDrawing> Runs(Drawing d)
        {
            if(d is GlyphRunDrawing run)yield return run;
            if(d is DrawingGroup group)
                foreach(var child in group.Children)foreach(var nested in Runs(child))yield return nested;
        }
        var face=Runs(drawing).First().GlyphRun.GlyphTypeface;
        if(!face.FontUri.OriginalString.Contains("H.UI;component",StringComparison.OrdinalIgnoreCase) ||
           !face.FamilyNames.Values.Any(n=>n.Contains("Vazirmatn")) || !face.CharacterToGlyphMap.ContainsKey('گ'))
            throw new Exception("Embedded Persian font unavailable in NuGet consumer");
        Console.WriteLine("Local NuGet consumer: transitive Core, four UI surfaces, shared controls and embedded Persian glyph passed.");
        app.Shutdown();
    }
}
"@ | Set-Content -LiteralPath (Join-Path $consumer 'Program.cs') -Encoding utf8
    dotnet restore $project --source $output --packages $cache -p:NuGetAudit=false
    if($LASTEXITCODE){throw 'Package-only restore failed'}
    $assets=Get-Content -LiteralPath (Join-Path $consumer 'obj/project.assets.json') -Raw | ConvertFrom-Json
    $resolved=@($assets.libraries.PSObject.Properties.Name)
    if(Compare-Object $resolved @('hamerstandr.HSuite.Core/1.2.20','hamerstandr.HSuite.UI/1.2.20')){throw 'Wrong dependency resolution'}
    dotnet run --project $project -c Release --no-restore
    if($LASTEXITCODE){throw 'Consumer build/run failed'}
    Write-Output 'Both exact archive allowlists, metadata checks, and package-only consumer passed.'
}finally{Pop-Location}
