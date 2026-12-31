using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace TrafficWatch.Services.Detail;

internal enum ConnectivityLevel { Checking, Disconnected, LocalNetwork, Intranet, Internet }

internal static class ConnectivityMonitor
{
    // No cookies, credentials, redirects, response bodies, or telemetry.
    // The four fixed HTTPS destinations are ordinary availability probes.
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false,
        UseProxy = false
    }) { Timeout = TimeSpan.FromSeconds(4) };

    internal static ConnectivityLevel Classify(bool? hasLink, bool domestic, bool global)
        => hasLink switch
        {
            null => ConnectivityLevel.Checking,
            false => ConnectivityLevel.Disconnected,
            _ when global => ConnectivityLevel.Internet,
            _ when domestic => ConnectivityLevel.Intranet,
            _ => ConnectivityLevel.LocalNetwork
        };

    internal static bool CanStartCapture(int opened, bool? link) => opened > 0 || link == false;

    internal static bool? HasNetworkLink()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces().Any(nic =>
                nic.OperationalStatus == OperationalStatus.Up &&
                nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                nic.NetworkInterfaceType != NetworkInterfaceType.Tunnel &&
                nic.GetIPProperties().UnicastAddresses.Any(a =>
                    !IPAddress.IsLoopback(a.Address) &&
                    !a.Address.Equals(IPAddress.Any) &&
                    !a.Address.Equals(IPAddress.IPv6Any)));
        }
        catch (NetworkInformationException) { return null; }
        catch (SystemException) { return null; }
    }

    internal static bool IsReachableStatus(HttpStatusCode code, bool require204)
        => require204 ? code == HttpStatusCode.NoContent :
            (int)code >= 200 && (int)code < 400 || code == HttpStatusCode.MethodNotAllowed;

    private static async Task<bool> ProbeAsync(string url, bool require204, CancellationToken token)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, url);
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false);
            return IsReachableStatus(response.StatusCode, require204);
        }
        catch (HttpRequestException) { return false; }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return false; }
    }

    internal static Task<ConnectivityLevel> CheckAsync(CancellationToken token)
        => CheckAsync(HasNetworkLink, ProbeAsync, token);

    internal static async Task<ConnectivityLevel> CheckAsync(Func<bool?> link,
        Func<string, bool, CancellationToken, Task<bool>> probe, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var initial = link();
        if (initial != true) return Classify(initial, false, false);
        // Independent endpoints: a single outage must not imply total disconnection.
        var results = await Task.WhenAll(
            probe("https://www.nic.ir/", false, token),
            probe("https://www.aparat.com/", false, token),
            probe("https://www.gstatic.com/generate_204", true, token),
            probe("https://www.microsoft.com/", false, token)).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return Classify(link(), results[0] || results[1], results[2] || results[3]);
    }

    internal static string Label(ConnectivityLevel level, string language = "fa") => language switch
    {
        "en" => level switch
        {
            ConnectivityLevel.Disconnected => "Network disconnected",
            ConnectivityLevel.LocalNetwork => "Local network only",
            ConnectivityLevel.Intranet => "Intranet only",
            ConnectivityLevel.Internet => "Internet connected",
            _ => "Checking connection..."
        },
        "ar" => level switch
        {
            ConnectivityLevel.Disconnected => "الشبكة غير متصلة",
            ConnectivityLevel.LocalNetwork => "الشبكة المحلية فقط",
            ConnectivityLevel.Intranet => "الشبكة الداخلية فقط",
            ConnectivityLevel.Internet => "الإنترنت متصل",
            _ => "جارٍ فحص الاتصال..."
        },
        _ => level switch
        {
            ConnectivityLevel.Disconnected => "شبکه و اتصالات قطع است",
            ConnectivityLevel.LocalNetwork => "فقط شبکه وصل است",
            ConnectivityLevel.Intranet => "فقط اینترانت وصل است",
            ConnectivityLevel.Internet => "اینترنت وصل است",
            _ => "در حال بررسی اتصال..."
        }
    };

    internal static string Explanation(string language = "fa") => language switch
    {
        "en" => "Direct HTTPS reachability: two Iranian and two international sites. A blocked or unavailable test site may affect the estimate; this does not guarantee every site is reachable.",
        "ar" => "اختبار HTTPS مباشر لموقعين إيرانيين وموقعين عالميين. حجب مواقع الاختبار قد يؤثر على النتيجة.",
        _ => "سنجش دسترسی مستقیم HTTPS به دو مقصد ایرانی و دو مقصد جهانی. مسدود بودن مقصد ممکن است نتیجه را تغییر دهد؛ وضعیت، تضمین دسترسی به همه سایت‌ها نیست."
    };

    internal static string ColorKey(ConnectivityLevel level) => level switch
    {
        ConnectivityLevel.Disconnected => "TrafficSend",
        ConnectivityLevel.LocalNetwork => "TrafficConnectionAmber",
        ConnectivityLevel.Intranet => "TrafficConnectionBlue",
        ConnectivityLevel.Internet => "TrafficConnectionGreen",
        _ => "TrafficMuted"
    };
}
