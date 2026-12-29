using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace H.Center;

internal static class TrustedPhones
{
    private const string RegistryPath = @"Software\HSuite\TrustedPhones";

    internal static string? VerifiedId(string publicKey, string proof, string pin, string challenge)
    {
        if (publicKey.Length is 0 or > 160 || proof.Length is 0 or > 120) return null;
        try
        {
            byte[] encodedKey = Convert.FromBase64String(publicKey);
            using var verifier = ECDsa.Create();
            verifier.ImportSubjectPublicKeyInfo(encodedKey, out int consumed);
            if (consumed != encodedKey.Length ||
                verifier.ExportParameters(false).Curve.Oid.Value != "1.2.840.10045.3.1.7")
                return null;
            byte[] input = Encoding.ASCII.GetBytes($"HSuite device v1|{pin}|{challenge}");
            if (!verifier.VerifyData(input, Convert.FromBase64String(proof), HashAlgorithmName.SHA256,
                    DSASignatureFormat.Rfc3279DerSequence))
                return null;
            return Convert.ToHexString(SHA256.HashData(verifier.ExportSubjectPublicKeyInfo()));
        }
        catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    internal static bool Contains(string id)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
        return key?.GetValue(id) is int value && value == 1;
    }

    internal static void Remember(string id)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
        key.SetValue(id, 1, RegistryValueKind.DWord);
    }

    internal static string[] List()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
        return key?.GetValueNames().Where(id => id.Length == 64 && id.All(char.IsAsciiHexDigitUpper))
            .Order(StringComparer.Ordinal).ToArray() ?? Array.Empty<string>();
    }

    internal static void Forget(string id)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegistryPath, writable:true);
        key?.DeleteValue(id, throwOnMissingValue:false);
    }
}
