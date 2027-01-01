using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using H.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace H.Center;

// A fresh list is relayed via Studio on every refresh. Public integer IDs are
// session-local, monotonically assigned, and never resolve to a different row.
// No local path or source URL is included in any phone response.
internal sealed class DownloadCenterSession(Func<DownloadCenterRequest,CancellationToken,Task<DownloadCenterReply?>> exchange,
    Func<string,string,Task<string?>> confirm,Func<bool> enabled)
{
    readonly object gate=new();
    readonly Dictionary<Guid,int> ids=new();
    readonly Dictionary<int,Guid> keys=new();
    readonly Dictionary<string,(int Id,DownloadCenterEntry Entry,long Until)> leases=new(StringComparer.Ordinal);
    int serial;int busy;
    sealed class BusyLease(Action release):IDisposable {public void Dispose()=>release();}
    BusyLease? Enter()=>Interlocked.CompareExchange(ref busy,1,0)==0?new(()=>Interlocked.Exchange(ref busy,0)):null;
    const long Limit=256L*1024*1024;
    const int MaxRequest=8192;
    bool Transferable(DownloadCenterEntry e)=>e.State=="completed"&&e.Size is >0 and <=Limit&&e.Received==e.Size&&e.Identity!=null;
    bool Streamable(DownloadCenterEntry e)=>Transferable(e)&&DownloadCenterFile.MediaType(e.Name)!=null;
    int Id(Guid key){
        lock(gate){
            if(ids.TryGetValue(key,out int id))return id;
            if(serial>=4096)return -1;
            ids.Add(key,id=++serial);keys.Add(id,key);return id;
        }
    }
    async Task<(DownloadCenterEntry? Entry,bool Unavailable)> Lookup(int id,CancellationToken ct)
    {
        Guid key;
        lock(gate){if(!keys.TryGetValue(id,out key))return (null,false);}
        var response=await exchange(new("list"),ct);
        return response is {Ok:true,Entries:not null}?(response.Entries.SingleOrDefault(row=>row.Key==key),false):(null,true);
    }
    async Task<DownloadCenterEntry?> Find(int id,CancellationToken ct)=>(await Lookup(id,ct)).Entry;
    static IResult MutationError(DownloadCenterReply? reply)=>reply?.Error switch{
        "stale-row"=>Results.StatusCode(412),"row-active"=>Results.StatusCode(423),
        "recycle-failed" or "rename-failed" or "rename-recovery"=>Results.StatusCode(422),
        "invalid-name"=>Results.BadRequest(),"name-conflict" or "same-name"=>Results.Conflict(),_=>reply==null?Results.StatusCode(503):Results.Conflict()};
    static string Details(DownloadCenterEntry e)=>e.Name+" • "+e.Size.ToString("N0")+" بایت\n"+(e.LocalPath??"(فقط سابقه)");
    void Revoke(int id){lock(gate){foreach(var key in leases.Where(x=>x.Value.Id==id).Select(x=>x.Key).ToArray())leases.Remove(key);}}
    static bool EmptyPost(HttpContext c)=>c.Request.ContentLength==0;
    internal void Map(WebApplication app)
    {
        app.MapGet("/download-center",async Task<IResult>(HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            var result=await exchange(new("list"),ctx.RequestAborted);
            if(result is not {Ok:true,Entries:not null})return Results.StatusCode(503);
            return Results.Json(result.Entries.Select(row=>new{id=Id(row.Key),name=row.Name,size=row.Size,received=row.Received,
                state=row.State,canReceive=Transferable(row),canStream=Streamable(row),canRemove=row.CanRemove,
                canRename=row.CanRename&&row.State=="completed",canDelete=row.CanDelete&&row.State=="completed",canPause=row.CanPause&&row.State is ("pending" or "downloading"),canResume=row.CanResume&&row.State is ("paused" or "stopped")}).Where(row=>row.id>0).ToArray());
        });
        app.MapPost("/download-center/enqueue",async Task<IResult>(HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(ctx.Request.ContentLength is not long n||n is <=0 or >MaxRequest)return Results.BadRequest();
            string input;
            try{
                byte[] data=new byte[(int)n];await ctx.Request.Body.ReadExactlyAsync(data,ctx.RequestAborted);
                input=new UTF8Encoding(false,true).GetString(data);
            }catch(Exception e) when(e is IOException or DecoderFallbackException or OperationCanceledException){return Results.BadRequest();}
            if(!RemoteDownloadPolicy.TryAddress(input,out var uri))return Results.BadRequest();
            if(await confirm("dc_enqueue",uri!.AbsoluteUri)==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            var result=await exchange(new("enqueue",Url:uri.AbsoluteUri),ctx.RequestAborted);
            return result?.Ok==true?Results.Text("OK"):result?.Error switch{
                "not-direct"=>Results.StatusCode(422),"unreachable"=>Results.StatusCode(502),_=>Results.StatusCode(503)};
        });
        foreach(string action in new[]{"pause","resume"}){
            app.MapPost("/download-center/{id:int}/"+action,async Task<IResult>(int id,HttpContext ctx)=>{
                if(!enabled())return Results.StatusCode(403);
                using var operation=Enter();if(operation==null)return Results.Conflict();
                if(!EmptyPost(ctx))return Results.BadRequest();
                var entry=await Find(id,ctx.RequestAborted);
                if(entry==null)return Results.NotFound();
                bool permitted=action=="pause"?entry.CanPause&&entry.State is ("pending" or "downloading"):entry.CanResume&&entry.State is ("paused" or "stopped");
                if(!permitted)return Results.Conflict();
                if(await confirm("dc_"+action,Details(entry))==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
                if((await exchange(new(action,entry.Key,Expected:entry),ctx.RequestAborted))?.Ok!=true)return Results.Conflict();
                return Results.Text("OK");
            });
        }
        app.MapPost("/download-center/{id:int}/remove",async Task<IResult>(int id,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(!EmptyPost(ctx))return Results.BadRequest();
            var lookup=await Lookup(id,ctx.RequestAborted);
            if(lookup.Unavailable)return Results.StatusCode(503);
            var entry=lookup.Entry;
            if(entry==null)return Results.NotFound();
            if(!entry.CanRemove)return Results.StatusCode(423);
            if(await confirm("dc_remove",Details(entry))==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            var reply=await exchange(new("remove",entry.Key,Expected:entry),ctx.RequestAborted);
            if(reply?.Ok!=true)return MutationError(reply);
            Revoke(id);return Results.Text("OK");
        });
        app.MapPost("/download-center/{id:int}/rename",async Task<IResult>(int id,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(ctx.Request.ContentLength is not long n||n is <=0 or >1024)return Results.BadRequest();
            string newName;
            try{
                byte[] data=new byte[(int)n];await ctx.Request.Body.ReadExactlyAsync(data,ctx.RequestAborted);
                newName=new UTF8Encoding(false,true).GetString(data);
            }catch(Exception e) when(e is IOException or DecoderFallbackException or OperationCanceledException){return Results.BadRequest();}
            var lookup=await Lookup(id,ctx.RequestAborted);
            if(lookup.Unavailable)return Results.StatusCode(503);
            var entry=lookup.Entry;
            if(entry==null||entry.State!="completed"||!entry.CanRename)return Results.NotFound();
            if(!DownloadCenterFile.ValidRename(entry.Name,newName))return Results.BadRequest();
            if(string.Equals(entry.Name,newName,StringComparison.OrdinalIgnoreCase))return Results.Conflict();
            if(await confirm("dc_rename",Details(entry)+"\nنام جدید: "+newName)==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            var reply=await exchange(new("rename",entry.Key,Expected:entry,NewName:newName),ctx.RequestAborted);
            if(reply?.Ok!=true)return MutationError(reply);
            Revoke(id);return Results.Text("OK");
        });
        app.MapPost("/download-center/{id:int}/delete",async Task<IResult>(int id,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(!EmptyPost(ctx))return Results.BadRequest();
            var lookup=await Lookup(id,ctx.RequestAborted);
            if(lookup.Unavailable)return Results.StatusCode(503);
            var entry=lookup.Entry;
            if(entry==null||entry.State!="completed"||!entry.CanDelete)return Results.NotFound();
            if(await confirm("dc_delete",Details(entry))==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            var reply=await exchange(new("delete",entry.Key,Expected:entry),ctx.RequestAborted);
            if(reply?.Ok!=true)return MutationError(reply);
            Revoke(id);return Results.Text("OK");
        });
        app.MapGet("/download-center/{id:int}/file",async Task<IResult>(int id,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(ctx.Request.Headers.ContainsKey("Range"))return Results.StatusCode(416);
            var entry=await Find(id,ctx.RequestAborted);
            if(entry==null||!Transferable(entry))return Results.NotFound();
            if(await confirm("dc_receive",Details(entry))==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            var stream=DownloadCenterFile.OpenVerified(entry);
            return stream==null?Results.NotFound():Results.Stream(stream,"application/octet-stream",entry.Name);
        });
        app.MapPost("/download-center/{id:int}/stream",async Task<IResult>(int id,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            using var operation=Enter();if(operation==null)return Results.Conflict();
            if(!EmptyPost(ctx))return Results.BadRequest();
            var entry=await Find(id,ctx.RequestAborted);
            if(entry==null||!Streamable(entry))return Results.NotFound();
            if(await confirm("dc_stream",Details(entry))==null||ctx.RequestAborted.IsCancellationRequested||!enabled())return Results.StatusCode(403);
            using(var verified=DownloadCenterFile.OpenVerified(entry)){if(verified==null)return Results.NotFound();}
            string token=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            lock(gate){
                foreach(var expired in leases.Where(x=>x.Value.Until<=Environment.TickCount64||x.Value.Id==id).Select(x=>x.Key).ToArray())leases.Remove(expired);
                if(leases.Count>=16)return Results.Conflict();
                leases[token]=(id,entry,Environment.TickCount64+15*60*1000L);
            }
            return Results.Json(new{token,mime=DownloadCenterFile.MediaType(entry.Name),size=entry.Size});
        });
        app.MapGet("/download-center/{id:int}/stream/{token}",IResult(int id,string token,HttpContext ctx)=>{
            if(!enabled())return Results.StatusCode(403);
            if(token.Length!=48||!token.All(char.IsAsciiHexDigitUpper))return Results.NotFound();
            DownloadCenterEntry entry;
            lock(gate){
                if(!leases.TryGetValue(token,out var lease)||lease.Id!=id||lease.Until<=Environment.TickCount64)return Results.NotFound();
                entry=lease.Entry;
            }
            if(!Streamable(entry))return Results.NotFound();
            var range=ctx.Request.Headers.Range;
            if(ctx.Request.Headers.ContainsKey("If-Range")||range.Count!=1||!System.Net.Http.Headers.RangeHeaderValue.TryParse(range[0],out var r)||r.Unit!="bytes"||
                r.Ranges.Count!=1)return Results.StatusCode(416);
            var item=r.Ranges.First();
            if(item.From is not long from||item.To is not long to||from<0||to<from||from>=entry.Size||to-from>=131072)
                return Results.StatusCode(416);
            var stream=DownloadCenterFile.OpenVerified(entry);
            return stream==null?Results.NotFound():Results.Stream(stream,DownloadCenterFile.MediaType(entry.Name),enableRangeProcessing:true);
        });
    }
}
