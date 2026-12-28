using System;
using System.IO;
using System.Security.Cryptography;

namespace H.Center;

/// <summary>The authenticated APK included by release packaging, never a downloaded substitute.</summary>
internal static class CompanionPackage
{
    internal const string FileName = "H-Suite-Companion.apk";
    internal static string PathFor(string bundle) => Path.Combine(bundle, "Android", FileName);

    internal static string? VerifiedPath(string bundle)
    {
        var marker=Path.Combine(bundle,"AndroidPackage.txt");
        if(!File.Exists(marker) || File.ReadAllText(marker).Trim()!="included")return null;
        var package = PathFor(bundle);
        var hashFile = package + ".sha256";
        if (!File.Exists(package) || !File.Exists(hashFile)) return null;
        var expected = File.ReadAllText(hashFile).Trim();
        if (expected.Length != 64 || !System.Text.RegularExpressions.Regex.IsMatch(expected, "^[0-9A-Fa-f]{64}$")) return null;
        using var stream = File.OpenRead(package);
        var actual = Convert.ToHexString(SHA256.HashData(stream));
        return actual.Equals(expected, StringComparison.OrdinalIgnoreCase) ? package : null;
    }
}
