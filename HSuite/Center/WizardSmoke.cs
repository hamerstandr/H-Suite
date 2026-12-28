using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace H.Center;

internal static class WizardSmoke
{
    internal static void Run()
    {
        void Require(bool good,string name){if(!good)throw new InvalidOperationException(name);}
        Require(Enum.GetValues<H.Core.ActionCode>().All(code=>Program.ActionLabel(code).Any(ch=>ch>=0x0600&&ch<=0x06ff)),"All six controls Persian");
        var localized=Program.PersianSummary("center · online\ntraffic · online\nmusic-player · 23%\ndownload-manager · 2 downloads\ntodo · 1 notebooks");
        Require(!localized.Contains("online")&&!localized.Contains("downloads")&&!localized.Contains("notebooks")&&localized.Contains("23%"),"Status localization preserves numbers");
        var names=new[]{"center","traffic","player","downloads","tasks","focus","notes","storage","drop","clipboard","gallery","remote","phone","server","link","help","update","theme","play","pause","save","stop"};
        foreach(var name in names)
        {
            Require(IconKit.Load(name).PixelWidth==128,"Missing PNG icon "+name);
            Require(File.Exists(Path.Combine(AppContext.BaseDirectory,"icons",name+".ico")),"Missing ICO "+name);
        }
        var toggle=new Button{Content="Start"};IconKit.Track(toggle,"server");
        Require(toggle.Content is StackPanel,"First iconized button");
        toggle.Content="Stop";
        Require(toggle.Content is StackPanel && System.Windows.Automation.AutomationProperties.GetName(toggle)=="Stop","Updated iconized button");
        var temp=Directory.CreateTempSubdirectory("HSuite-wizard-test-");
        try{
            Require(CompanionPackage.VerifiedPath(temp.FullName)==null,"No Android false-positive");
            var apk=CompanionPackage.PathFor(temp.FullName);Directory.CreateDirectory(Path.GetDirectoryName(apk)!);
            // Synthetic non-installable fixture; tests the installed bundle hash/marker only.
            File.WriteAllBytes(apk,new byte[]{1,2,3,4,5});
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(apk)));
            File.WriteAllText(apk+".sha256",hash);
            var marker=Path.Combine(temp.FullName,"AndroidPackage.txt");
            File.WriteAllText(marker,"none");
            Require(CompanionPackage.VerifiedPath(temp.FullName)==null,"Stale Android excluded on Windows-only setup");
            File.WriteAllText(marker,"included");
            Require(CompanionPackage.VerifiedPath(temp.FullName)==apk,"Integrity check");
            File.AppendAllText(apk,"modified");
            Require(CompanionPackage.VerifiedPath(temp.FullName)==null,"Tampered APK denied");
            var wizard=new ConnectionWizard(temp.FullName,_=>throw new InvalidOperationException("Unexpected launch"));
            wizard.VerifyNavigation();
            wizard.Close();
        } finally{
            // This method owns only its unique temporary fixture.
            File.Delete(Path.Combine(temp.FullName,"AndroidPackage.txt"));
            File.Delete(CompanionPackage.PathFor(temp.FullName)+".sha256");
            File.Delete(CompanionPackage.PathFor(temp.FullName));
            Directory.Delete(Path.Combine(temp.FullName,"Android"));
            Directory.Delete(temp.FullName);
        }
        Console.WriteLine("Wizard smoke PASS: 22 dual-format icons, button captions, APK missing/stale/valid/tampered, all 3 wizard pages");
    }
}
