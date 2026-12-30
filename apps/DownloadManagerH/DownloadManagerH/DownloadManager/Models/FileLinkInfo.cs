using H.Core;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace DownloadManagerH.Models;

public sealed record FileLinkInfo(string Name, long? Bytes, bool Ranges, bool Redirected, string Host)
{
    static readonly Regex Episode = new(
        @"^/[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}/(0x[a-f0-9]+)/(\d{3,4}p)/$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? EpisodeName(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
            uri.IdnHost != "dl.telewebion.ir" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 ||
            uri.Fragment.Length != 0) return null;
        var match = Episode.Match(uri.AbsolutePath);
        return match.Success ? $"Telewebion-{match.Groups[1].Value}-{match.Groups[2].Value}.mp4" : null;
    }

    // Resolve the official URL anew for every request. CDN URLs never enter the queue.
    internal static readonly HttpClient EpisodeClient = new(new EpisodeHandler())
        { Timeout = TimeSpan.FromMinutes(10) };

    sealed class EpisodeHandler() : DelegatingHandler(new SocketsHttpHandler
        { UseCookies = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(12) })
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Method != HttpMethod.Get || EpisodeName(request.RequestUri?.AbsoluteUri) == null)
                throw new HttpRequestException("Invalid episode");
            var response = await base.SendAsync(request, token).ConfigureAwait(false);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                var target = response.Headers.Location;
                response.Dispose();
                if (target is not { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true } ||
                    target.IdnHost != "dl-siloo.telewebion.ir" || target.UserInfo.Length != 0 ||
                    !target.AbsolutePath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                    throw new HttpRequestException("Unexpected episode redirect");
                using var next = new HttpRequestMessage(HttpMethod.Get, target);
                next.Headers.Range = request.Headers.Range;
                next.Headers.IfRange = request.Headers.IfRange;
                next.Headers.AcceptEncoding.ParseAdd("identity");
                response = await base.SendAsync(next, token).ConfigureAwait(false);
            }
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant()
                is not ("video/mp4" or "application/octet-stream"))
            {
                response.Dispose();
                throw new HttpRequestException("Episode unavailable. Refresh the official download link.");
            }
            return response;
        }
    }

    public static async Task<FileLinkInfo> InspectAsync(string url, CancellationToken token)
    {
        var episode = EpisodeName(url);
        if (episode == null && !RemoteDownloadPolicy.TryAddress(url, out _))
            throw new HttpRequestException("Only public links can be inspected");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new RangeHeaderValue(0, 0);
        request.Headers.AcceptEncoding.ParseAdd("identity");
        var client = episode == null ? RemoteDownloadPolicy.Client : EpisodeClient;
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        var final = response.RequestMessage?.RequestUri ?? request.RequestUri!;
        var headers = response.Content.Headers;
        var partial = (int)response.StatusCode == 206;
        if (partial && headers.ContentRange is not { From: 0, To: 0, Unit: "bytes" })
            throw new HttpRequestException("Invalid range");
        var name = episode ?? headers.ContentDisposition?.FileNameStar ?? headers.ContentDisposition?.FileName
            ?? Uri.UnescapeDataString(Path.GetFileName(final.AbsolutePath));
        name = name.Trim('"', ' ');
        if (!ManagedDownloadPipe.ValidName(name) || name.Any(char.IsControl)) name = "";
        return new(name, partial ? headers.ContentRange?.Length : headers.ContentLength, partial,
            request.RequestUri != final, final.IdnHost);
    }
}
