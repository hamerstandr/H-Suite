using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Linq;
using System.Text.Json;

namespace H.Center;

internal static class SharedAudioSmoke
{
    static int AvailablePort(){
        using var listener=new TcpListener(IPAddress.Loopback,0);
        listener.Start();return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
    static void Check(bool condition,string context){if(!condition)throw new Exception("Media/file QA: "+context);}
    static byte[] SilentWav(){
        // Deterministic protocol-only fixture, no real music or user recording.
        using var ms=new MemoryStream();using var w=new BinaryWriter(ms);
        const int payload=320000;
        w.Write("RIFF"u8);w.Write(36+payload);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);
        w.Write((short)1);w.Write(8000);w.Write(16000);w.Write((short)2);w.Write((short)16);
        w.Write("data"u8);w.Write(payload);w.Write(new byte[payload]);return ms.ToArray();
    }
    internal static async Task Run(){
        var folder=Directory.CreateTempSubdirectory("hsuite-media-qa-");
        try{
            string music=Path.Combine(folder.FullName,"silent.wav");
            string sent=Path.Combine(folder.FullName,"transfer-fixture.bin");
            string received=Path.Combine(folder.FullName,"received.bin");
            var wav=SilentWav();var data=Enumerable.Range(0,200000).Select(i=>(byte)(i%251)).ToArray();
            await File.WriteAllBytesAsync(music,wav);await File.WriteAllBytesAsync(sent,data);
            using var audio=SharedAudio.Select(music);
            string nextPath=Path.Combine(folder.FullName,"silent-next.wav");
            var nextWav=wav.ToArray();
            nextWav[^2]=1;
            await File.WriteAllBytesAsync(nextPath,nextWav);
            using var next=SharedAudio.Select(nextPath);
            Check(audio.Name=="silent.wav"&&audio.Length==wav.LongLength&&audio.ContentType=="audio/wav","selected metadata");
            try{using var bad=SharedAudio.Select(sent);throw new Exception("Unsupported audio accepted");}catch(IOException){}
            string empty=Path.Combine(folder.FullName,"empty.mp3");await File.WriteAllBytesAsync(empty,Array.Empty<byte>());
            try{using var bad=SharedAudio.Select(empty);throw new Exception("Empty audio accepted");}catch(IOException){}
            string large=Path.Combine(folder.FullName,"large.wav");
            using(var file=File.Create(large))file.SetLength(SharedAudio.Limit+1);
            try{using var bad=SharedAudio.Select(large);throw new Exception("Oversized audio accepted");}catch(IOException){}
            using(var first=audio.OpenRange())using(var second=audio.OpenRange()){
                first.Seek(32,SeekOrigin.Begin);second.Seek(64,SeekOrigin.Begin);
                Check(first.ReadByte()==wav[32]&&second.ReadByte()==wav[64]&&first.Position==33&&second.Position==65,"independent range positions");
            }
            using var cert=LinkWindow.CreateNativeCertificate(IPAddress.Loopback);
            var fingerprint=cert.GetCertHashString(HashAlgorithmName.SHA256);
            var key=new string('F',48);int approvals=0;
            async Task Test(string mode,SharedAudio? selection,bool native=true){
                int port=AvailablePort();
                await using var app=LinkWindow.Create(mode,mode=="drop"?new[]{sent}:Array.Empty<string>(),key,IPAddress.Loopback,cert,
                    (action,len)=>Task.FromResult<string?>(action=="file"&&len==data.Length.ToString()?received:null),
                    confirmPair:native?()=>{approvals++;return Task.FromResult(true);}:null,audio:selection,port:port,playlist:selection==null?null:new[]{selection,next});
                await app.StartAsync();
                try{
                    using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),AllowAutoRedirect=false,
                      ServerCertificateCustomValidationCallback=(_,peer,_,errors)=>peer!=null&&peer.GetCertHashString(HashAlgorithmName.SHA256)==fingerprint&&
                      (errors&~System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors)==0};
                    using var client=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:"+port)};
                    client.DefaultRequestHeaders.Add("X-HSuite","1");
                    using(var forbidden=await client.GetAsync("/audio"))Check(forbidden.StatusCode==HttpStatusCode.Forbidden,"unpaired audio denied");
                    using(var forbidden=await client.GetAsync("/audio/1"))Check(forbidden.StatusCode==HttpStatusCode.Forbidden,"unpaired playlist denied");
                    client.DefaultRequestHeaders.Add("X-Code",key);
                    using(var pair=await client.PostAsync("/pair",null)){
                        Check(pair.StatusCode==HttpStatusCode.OK,"pair approved");
                        using var info=JsonDocument.Parse(await pair.Content.ReadAsStringAsync());
                        Check(info.RootElement.GetProperty("audio").GetBoolean()==(native&&mode=="remote"&&selection!=null),"audio availability");
                        if(native&&selection!=null&&mode=="remote")Check(info.RootElement.GetProperty("audioName").GetString()=="silent.wav","name only");
                    }
                    client.DefaultRequestHeaders.Remove("X-Code");
                    if(native&&mode=="remote"&&selection!=null){
                        using(var info=JsonDocument.Parse(await client.GetStringAsync("/session"))){
                            var names=info.RootElement.GetProperty("audioTracks").EnumerateArray().Select(e=>e.GetString());
                            Check(names.SequenceEqual(new[]{"silent.wav","silent-next.wav"}),"ordered playlist");
                        }
                        using(var second=await client.GetAsync("/audio/1")){
                            Check(second.IsSuccessStatusCode && (await second.Content.ReadAsByteArrayAsync()).SequenceEqual(nextWav),
                                "indexed playlist bytes");
                        }
                        using(var missing=await client.GetAsync("/audio/2"))Check(missing.StatusCode==HttpStatusCode.NotFound,"unknown track");
                        using(var whole=await client.GetAsync("/audio")){
                            Check(whole.StatusCode==HttpStatusCode.OK&&whole.Content.Headers.ContentType?.MediaType=="audio/wav"&&whole.Content.Headers.ContentLength==wav.Length,"stream headers");
                            Check((await whole.Content.ReadAsByteArrayAsync()).SequenceEqual(wav),"whole audio bytes");
                        }
                        async Task Range(int start,int end){
                            using var request=new HttpRequestMessage(HttpMethod.Get,"/audio");
                            request.Headers.Range=new RangeHeaderValue(start,end);
                            using var segment=await client.SendAsync(request);
                            Check(segment.StatusCode==HttpStatusCode.PartialContent&&segment.Content.Headers.ContentRange?.ToString()==$"bytes {start}-{end}/{wav.Length}"&&segment.Content.Headers.ContentLength==end-start+1&&segment.Content.Headers.ContentType?.MediaType=="audio/wav","range headers");
                            Check((await segment.Content.ReadAsByteArrayAsync()).SequenceEqual(wav.Skip(start).Take(end-start+1)),"range exact bytes");
                        }
                        await Task.WhenAll(Range(0,131071),Range(131072,262143),Range(262144,wav.Length-1));
                        using(var invalid=new HttpRequestMessage(HttpMethod.Get,"/audio")){
                            invalid.Headers.Range=new RangeHeaderValue(wav.Length+1,null);
                            using var refused=await client.SendAsync(invalid);Check(refused.StatusCode==HttpStatusCode.RequestedRangeNotSatisfiable,"out-of-range denied");
                        }
                        using(var cross=new HttpRequestMessage(HttpMethod.Get,"/audio")){
                            cross.Headers.Add("Sec-Fetch-Site","cross-site");using var refused=await client.SendAsync(cross);Check(refused.StatusCode==HttpStatusCode.Forbidden,"cross-site denied");
                        }
                        using var denied=await client.GetAsync("/audio/other");Check(denied.StatusCode==HttpStatusCode.NotFound,"arbitrary path unavailable");
                    }else{
                        using var missing=await client.GetAsync("/audio");Check(missing.StatusCode==HttpStatusCode.NotFound,"not shared in this session");
                    }
                    if(mode=="drop"){
                        using(var download=await client.GetAsync("/file/0")){
                            Check(download.StatusCode==HttpStatusCode.OK&&download.Content.Headers.ContentLength==data.Length,"drop download");
                            Check((await download.Content.ReadAsByteArrayAsync()).SequenceEqual(data),"download exact bytes");
                        }
                        using(var upload=await client.PostAsync("/upload",new ByteArrayContent(data))){
                            Check(upload.StatusCode==HttpStatusCode.OK,"approved upload");Check((await File.ReadAllBytesAsync(received)).SequenceEqual(data),"upload exact bytes");
                        }
                        using(var refused=await client.PostAsync("/upload",new ByteArrayContent(new byte[24])))Check(refused.StatusCode==HttpStatusCode.Forbidden,"unapproved upload");
                        Check((await File.ReadAllBytesAsync(received)).SequenceEqual(data),"denial did not change file");
                    }
                }finally{await app.StopAsync();}
            }
            await Test("remote",audio);await Test("remote",null);await Test("drop",audio);await Test("remote",audio,false);
            Check(approvals==3,"desktop confirmations");
            Console.WriteLine("Media/file QA PASS: paired HTTPS playlist, full and parallel ranges; invalid/cross-site/unpaired denied; exact 200000-byte drop download and approved upload; no path lookup.");
        }finally{foreach(var f in folder.GetFiles())f.Delete();folder.Delete(false);}
    }
}