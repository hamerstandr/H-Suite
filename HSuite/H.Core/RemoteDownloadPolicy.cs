using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.IO;

namespace H.Core;

// Remote requests are not ordinary desktop Web sessions: no cookies, proxies,
// local addresses, authentication, client-supplied signed URLs, or protected playback manifests.
// DNS is checked at the actual socket connect (not an earlier vulnerable lookup).
public sealed class RemoteFileRejectedException(string message) : HttpRequestException(message) { }
public static class RemoteDownloadPolicy
{
    public static bool PublicAddress(IPAddress a)
    {
        if(a.IsIPv4MappedToIPv6)a=a.MapToIPv4();
        byte[] b=a.GetAddressBytes();
        if(b.Length==4){
            int x=b[0],y=b[1],z=b[2];
            return x is >0 and <224 && x!=10&&x!=127&&!(x==100&&y is >=64 and <=127)&&
                !(x==169&&y==254)&&!(x==172&&y is >=16 and <=31)&&
                !(x==192&&(y==168||y==0||y==88&&z==99))&&
                !(x==198&&(y is 18 or 19||y==51&&z==100))&&!(x==203&&y==0&&z==113);
        }
        // Current globally routable unicast IPv6 only; reject special-purpose,
        // transition and documentation blocks (including NAT64's non-global prefix).
        return b.Length==16 && (b[0]&0xe0)==0x20&&
            !(b[0]==0x20&&b[1]==0x01&&(b[2]<=0x01||b[2]==0x0d&&b[3]==0xb8))&&
            !(b[0]==0x20&&b[1]==0x02)&&!(b[0]==0x3f&&b[1]==0xff);
    }
    public static bool TryAddress(string? text,out Uri? uri)
    {
        uri=null;
        if(string.IsNullOrWhiteSpace(text)||text.Length>2048||text!=text.Trim()||text.Any(char.IsControl)||
            !Uri.TryCreate(text,UriKind.Absolute,out var parsed)||parsed.Scheme is not ("http" or "https")||
            !parsed.IsDefaultPort||parsed.IsLoopback||parsed.UserInfo.Length!=0||parsed.Fragment.Length!=0||
            (parsed.Query.Length!=0&&!OfficialPublicMetadata(text)))
            return false;
        string host=parsed.IdnHost.TrimEnd('.').ToLowerInvariant();
        if(host.Length==0||host=="localhost"||host.EndsWith(".localhost")||host.EndsWith(".local")||host.EndsWith(".internal")||
            new[]{"youtube.com","youtu.be","youtube-nocookie.com","googlevideo.com","ytimg.com","youtube.googleapis.com","youtubei.googleapis.com"}
            .Any(d=>host==d||host.EndsWith("."+d,StringComparison.Ordinal)))return false;
        if(IPAddress.TryParse(parsed.DnsSafeHost.Trim('[',']'),out var address)){if(!PublicAddress(address))return false;}
        else if(parsed.HostNameType!=UriHostNameType.Dns||!host.Contains('.'))return false;
        try{
            var name=Uri.UnescapeDataString(parsed.AbsolutePath);
            if(name.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".mpd",StringComparison.OrdinalIgnoreCase)||
                name.EndsWith(".m3u",StringComparison.OrdinalIgnoreCase))return false;
        }catch(UriFormatException){return false;}
        uri=parsed;return true;
    }
    // Exact public metadata on a user-selected visible official download link.
    // Validate the ORIGINAL spelling before Uri canonicalization. No arbitrary
    // decoding, partial fields, alternate origins, extra or duplicate keys.
    static bool OfficialPublicMetadata(string text)
    {
        var match=System.Text.RegularExpressions.Regex.Match(text,@"\Ahttps://dl\.telewebion\.ir/[a-fA-F0-9]{8}-(?:[a-fA-F0-9]{4}-){3}[a-fA-F0-9]{12}/(0x[a-fA-F0-9]+)/([0-9]{3,4}p)/\?([^#]+)\z");
        if(!match.Success)return false;
        string episode=match.Groups[1].Value,quality=match.Groups[2].Value;
        var required=new Dictionary<string,string>(StringComparer.Ordinal){
            ["coid"]=episode,["ql"]=quality,["dl"]="telewebion.ir%2Fepisode%2F"+episode,["up"]="home"};
        foreach(string part in match.Groups[3].Value.Split('&')){
            int i=part.IndexOf('=');
            if(i<=0||!required.Remove(part[..i],out string? expected)||expected!=part[(i+1)..])return false;
        }
        return required.Count==0;
    }
    // Only the established official Telewebion download endpoint may resolve
    // directly to its exact CDN host. A temporary query from the site itself
    // is used in memory for that request; phone-supplied signed queries remain rejected.
    static bool OfficialEpisode(Uri uri) => uri.Scheme=="https"&&uri.IdnHost=="dl.telewebion.ir"&&
        System.Text.RegularExpressions.Regex.IsMatch(uri.AbsolutePath,@"^/[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}/0x[a-f0-9]+/[0-9]{3,4}p/$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static bool OfficialEpisodeRedirect(Uri initial,Uri destination) =>
        OfficialEpisode(initial)&&destination.Scheme=="https"&&destination.IdnHost=="dl-siloo.telewebion.ir"&&
        destination.IsDefaultPort&&destination.UserInfo.Length==0&&destination.Fragment.Length==0&&
        destination.AbsoluteUri.Length<=2048&&destination.AbsolutePath.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)&&
        TryAddress(new UriBuilder(destination){Query=""}.Uri.AbsoluteUri,out _);
    // Redirects may add ordinary campaign tracking. Strip it, never forward it.
    // This does not accept phone-supplied queries, signed URLs, credentials,
    // arbitrary parameters or streaming manifests. Every resulting hop still
    // uses TryAddress and the socket-level public-address check.
    static bool TryPublicRedirect(Uri next,out Uri? valid)
    {
        valid=null;
        if(next.Query.Length==0)return TryAddress(next.AbsoluteUri,out valid);
        if(next.Scheme!="https"||next.UserInfo.Length!=0||next.Fragment.Length!=0||
            !next.IsDefaultPort||next.AbsoluteUri.Length>2048)return false;
        var found=new HashSet<string>(StringComparer.Ordinal);
        foreach(var pair in next.Query[1..].Split('&')){
            var m=System.Text.RegularExpressions.Regex.Match(pair,@"\Autm_(source|medium|campaign|content|term|id)=([A-Za-z0-9._~-]{1,128})\z");
            if(!m.Success||!found.Add(m.Groups[1].Value))return false;
        }
        return TryAddress(new UriBuilder(next){Query=""}.Uri.AbsoluteUri,out valid);
    }
    public static bool AllPublic(IReadOnlyCollection<IPAddress> addresses)=>addresses.Count>0&&addresses.All(PublicAddress);
    public static readonly HttpClient Client=CreateClient();
    static HttpClient CreateClient()
    {
        var transport=new SocketsHttpHandler{
            AllowAutoRedirect=false,UseCookies=false,UseProxy=false,Credentials=null,PreAuthenticate=false,
            ConnectTimeout=TimeSpan.FromSeconds(15),PooledConnectionLifetime=TimeSpan.FromMinutes(2),
            ConnectCallback=async(ctx,ct)=>{
                var addresses=IPAddress.TryParse(ctx.DnsEndPoint.Host,out var literal)?new[]{literal}:
                    await Dns.GetHostAddressesAsync(ctx.DnsEndPoint.Host,ct).ConfigureAwait(false);
                if(!AllPublic(addresses))throw new HttpRequestException("Remote address is private or reserved");
                foreach(var a in addresses){
                    var socket=new Socket(a.AddressFamily,SocketType.Stream,ProtocolType.Tcp){NoDelay=true};
                    try{await socket.ConnectAsync(new IPEndPoint(a,ctx.DnsEndPoint.Port),ct).ConfigureAwait(false);return new NetworkStream(socket,ownsSocket:true);}
                    catch(SocketException){socket.Dispose();}
                    catch{socket.Dispose();throw;}
                }
                throw new HttpRequestException("Public host unavailable");
            }
        };
        return new HttpClient(new RedirectGuard(transport)){Timeout=TimeSpan.FromMinutes(10)};
    }
    sealed class RedirectGuard(HttpMessageHandler transport):DelegatingHandler(transport)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage original,CancellationToken ct)
        {
            if(original.Method!=HttpMethod.Get||!TryAddress(original.RequestUri?.AbsoluteUri,out var current))throw new RemoteFileRejectedException("Only public direct file links are allowed");
            var initial=current!;
            bool temporaryEpisode=false;
            for(int i=0;i<=5;i++){
                using var request=new HttpRequestMessage(HttpMethod.Get,current);
                if(original.Headers.Range!=null)request.Headers.Range=original.Headers.Range;
                if(original.Headers.IfRange!=null)request.Headers.IfRange=original.Headers.IfRange;
                request.Headers.AcceptEncoding.ParseAdd("identity");
                // Standard app identification, not a browser impersonation.
                request.Headers.UserAgent.ParseAdd("H-Suite-DownloadManager/1.0 (+https://github.com/hamerstandr/H-Suite)");
                HttpResponseMessage response;
                try{response=await base.SendAsync(request,ct).ConfigureAwait(false);}
                catch(HttpRequestException) when(temporaryEpisode){
                    // Never include the ephemeral CDN URL or transport inner message.
                    throw new HttpRequestException("Official download endpoint unavailable. Select the download again.");
                }
                if((int)response.StatusCode is 301 or 302 or 303 or 307 or 308){
                    var location=response.Headers.Location;response.Dispose();
                    if(i==5||temporaryEpisode||location==null||!Uri.TryCreate(current!,location,out var next)||
                        (current!.Scheme=="https"&&next.Scheme!="https"))
                        throw new RemoteFileRejectedException("Unsafe redirect");
                    if(i==0&&OfficialEpisodeRedirect(initial,next)){
                        current=next;temporaryEpisode=true;continue;
                    }
                    // The first-party metadata exception is for explicitly
                    // selected initial links only, never arbitrary redirects.
                    if(!TryPublicRedirect(next,out var valid))throw new RemoteFileRejectedException("Unsafe redirect");
                    current=valid;continue;
                }
                if(response.IsSuccessStatusCode){
                    var mime=response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant()??"";
                    if(mime=="text/html"||mime=="application/xhtml+xml"||mime.Contains("mpegurl")||mime=="application/dash+xml"||(temporaryEpisode&&mime is not ("video/mp4" or "application/octet-stream"))){
                        response.Dispose();throw new RemoteFileRejectedException("A player page or streaming manifest is not a direct file");
                    }
                }
                // Do not expose an ephemeral redirect URI in response metadata.
                if(temporaryEpisode)response.RequestMessage=original;
                return response;
            }
            throw new RemoteFileRejectedException("Redirect limit");
        }
    }
    // An in-memory transport exercises the exact redirect handler, never making
    // outside network requests. The socket path applies the same address predicate.
    public static async Task ExerciseSyntheticAsync()
    {
        foreach(var address in new[]{"0.0.0.0","127.1.2.3","169.254.169.254","10.1.2.3","172.16.0.1","192.168.1.1","100.64.0.1","192.0.2.1","198.18.0.1","198.51.100.1","203.0.113.1","224.0.0.1","::","::1","fc00::1","fe80::1","::ffff:127.0.0.1","2001:db8::1","2002::1","ff00::1"})
            if(PublicAddress(IPAddress.Parse(address)))throw new Exception("Reserved address accepted "+address);
        if(!AllPublic(new[]{IPAddress.Parse("8.8.8.8"),IPAddress.Parse("2606:4700::1111")})||
            AllPublic(new[]{IPAddress.Parse("8.8.8.8"),IPAddress.Parse("127.0.0.1")}))throw new Exception("Mixed DNS set");
        foreach(string url in new[]{"file:///C:/test","https://u:p@example.com/a","https://example.com/a?token=abc","http://127.1/a","http://2130706433/a","http://0x7f000001/a","http://[::1]/a","https://example.com:8080/a","https://x.local/a","https://youtube.com/watch","https://r.googlevideo.com/v","https://example.com/list.m3u8"})
            if(TryAddress(url,out _))throw new Exception("Unsafe link accepted");
        foreach(string target in new[]{"http://127.0.0.1/a","https://googlevideo.com/a","https://example.org/file?x=1","http://example.org/file"}){
            var fixture=new RedirectFixture(target);
            using var guarded=new HttpClient(new RedirectGuard(fixture));
            bool blocked=false;
            try{using var res=await guarded.GetAsync("https://example.com/file");}
            catch(HttpRequestException){blocked=true;}
            if(!blocked||fixture.Calls!=1)throw new Exception("Redirect policy bypass");
        }
        const string official="https://dl.telewebion.ir/12345678-1234-1234-1234-123456789abc/0x1234/360p/";
        const string temp="https://dl-siloo.telewebion.ir/public-file.mp4?fixture=ephemeral";
        const string metadata="?coid=0x1234&ql=360p&dl=telewebion.ir%2Fepisode%2F0x1234&up=home";
        if(!TryAddress(official+metadata,out var visible)||visible?.AbsoluteUri!=official+metadata||
            !TryAddress(official+"?up=home&dl=telewebion.ir%2Fepisode%2F0x1234&ql=360p&coid=0x1234",out _)||
            !TryAddress("https://example.org/file.txt",out _))throw new Exception("Public visible download offer rejected");
        foreach(string invalid in new[]{
            official+metadata+"&token=secret",official+metadata+"&coid=0x1234",official+metadata.Replace("coid=0x1234","coid=0x1235"),
            official+metadata.Replace("ql=360p","ql=480p"),official+metadata.Replace("%2F0x1234","%2F0x1235"),
            official+metadata.Replace("%2F","%252F"),official+metadata.Replace("%2F","/"),official+metadata.Replace("%2F","%2f"),
            official+metadata.Replace("up=home","up=other"),official+metadata.Replace("coid=","%63oid="),
            official+metadata.Replace("&up=home",""),official+metadata+"#fragment",official.Replace("https://","http://")+metadata,
            official.Replace("dl.telewebion.ir","dl.telewebion.ir.evil.example")+metadata,
            official.Replace("dl.telewebion.ir","dl.telewebion.ir:443")+metadata,
            official.Replace("/0x1234/","/0x1234/../0x1234/")+metadata})
            if(TryAddress(invalid,out _))throw new Exception("Unexpected public metadata acceptance");
        var redirectedMetadata=new RedirectFixture(official+metadata);
        using(var guard=new HttpClient(new RedirectGuard(redirectedMetadata))){
            bool blocked=false;
            try{using var res=await guard.GetAsync("https://example.org/file");}
            catch(RemoteFileRejectedException){blocked=true;}
            if(!blocked||redirectedMetadata.Calls!=1)throw new Exception("Metadata redirect scope bypass");
        }
        var metadataEpisode=new RedirectFixture(temp);
        using(var guard=new HttpClient(new RedirectGuard(metadataEpisode))){
            using var request=new HttpRequestMessage(HttpMethod.Get,official+metadata);request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(0,9);
            using var res=await guard.SendAsync(request);
            if(res.StatusCode!=HttpStatusCode.OK||metadataEpisode.Calls!=2||!metadataEpisode.HeadersSafe||
                res.RequestMessage?.RequestUri?.AbsoluteUri!=official+metadata)throw new Exception("Metadata official redirect not bounded");
        }
        if(TryAddress(temp,out _)||TryAddress(official+"?fixture=ephemeral",out _))throw new Exception("Phone-supplied temporary URL accepted");
        var episode=new RedirectFixture(temp);
        using(var guarded=new HttpClient(new RedirectGuard(episode))){
            using var request=new HttpRequestMessage(HttpMethod.Get,official);
            request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(0,9);
            using var res=await guarded.SendAsync(request);
            if(res.StatusCode!=HttpStatusCode.OK||episode.Calls!=2||!episode.HeadersSafe||
                res.RequestMessage?.RequestUri?.AbsoluteUri!=official)throw new Exception("Official redirect must be ephemeral and bounded");
        }
        foreach(var wrong in new[]{(official,"https://evil.example/public-file.mp4?fixture=ephemeral"),
            (official,"https://dl-siloo.telewebion.ir/x.m3u8?fixture=ephemeral"),
            ("https://example.com/file",temp),("https://dl.telewebion.ir/not-an-episode",temp)}){
            var fixture=new RedirectFixture(wrong.Item2);
            using var guarded=new HttpClient(new RedirectGuard(fixture));
            bool rejected=false;
            try{using var res=await guarded.GetAsync(wrong.Item1);}
            catch(RemoteFileRejectedException){rejected=true;}
            if(!rejected||fixture.Calls!=1)throw new Exception("Temporary redirect scope violation");
        }
        foreach(string mime in new[]{"text/html","application/xhtml+xml","application/vnd.apple.mpegurl","application/dash+xml"}){
            var fixture=new RedirectFixture("https://example.org/file",mime);
            using var guarded=new HttpClient(new RedirectGuard(fixture));
            bool rejected=false;
            try{using var res=await guarded.GetAsync("https://example.com/file");}
            catch(RemoteFileRejectedException){rejected=true;}
            if(!rejected||fixture.Calls!=2)throw new Exception("Player/manifest response was accepted");
        }
        foreach(var target in new[]{
            "https://example.org/file?utm_source=public&token=secret",
            "https://example.org/file?utm_source=one&utm_source=two",
            "https://example.org/file?utm_source=bad%26token",
            "https://127.0.0.1/file?utm_source=public",
            "https://example.org/list.m3u8?utm_source=public"}){
            var fixture=new RedirectFixture(target);
            using var guard=new HttpClient(new RedirectGuard(fixture));
            bool blocked=false;
            try{using var res=await guard.GetAsync("https://example.com/file");}
            catch(RemoteFileRejectedException){blocked=true;}
            if(!blocked||fixture.Calls!=1)throw new Exception("Unsafe tracking redirect accepted");
        }
        var marketing=new RedirectFixture("https://example.org/file.webm?utm_source=commons.wikimedia.org&utm_campaign=index&utm_content=original","video/webm");
        using(var guard=new HttpClient(new RedirectGuard(marketing))){
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://example.com/file.webm");
            request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(0,9);
            using var res=await guard.SendAsync(request);
            if(res.StatusCode!=HttpStatusCode.OK||marketing.Calls!=2||!marketing.HeadersSafe||
                marketing.LastUri!="https://example.org/file.webm")throw new Exception("Tracking was not stripped from redirect");
        }
        if(TryAddress("https://example.org/file.webm?utm_source=public",out _))throw new Exception("Phone-supplied tracking query accepted");
        var safe=new RedirectFixture("https://example.org/file");
        using(var guarded=new HttpClient(new RedirectGuard(safe))){
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://example.com/file");
            request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(0,9);
            request.Headers.Authorization=new("Basic","fixture");
            request.Headers.Add("Cookie","fixture=1");
            using var res=await guarded.SendAsync(request);
            if(res.StatusCode!=HttpStatusCode.OK||safe.Calls!=2||!safe.HeadersSafe)throw new Exception("Safe redirect/header handling");
        }
    }
    sealed class RedirectFixture(string destination,string finalMime="video/mp4"):HttpMessageHandler
    {
        public int Calls; public bool HeadersSafe=true; public string? LastUri;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Calls++; LastUri=request.RequestUri?.AbsoluteUri;
            HeadersSafe&=!request.Headers.Contains("Cookie")&&request.Headers.Authorization==null&&request.Headers.Range?.Ranges.First().From==0&&request.Headers.UserAgent.ToString().StartsWith("H-Suite-DownloadManager/",StringComparison.Ordinal);
            var response=new HttpResponseMessage(Calls==1?HttpStatusCode.Redirect:HttpStatusCode.OK);
            if(Calls==1)response.Headers.Location=new Uri(destination);
            else {response.Content=new ByteArrayContent(new byte[]{1,2,3});response.Content.Headers.ContentType=new(finalMime);}
            return Task.FromResult(response);
        }
    }

}
