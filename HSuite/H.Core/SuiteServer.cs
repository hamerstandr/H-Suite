using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Buffers.Binary;
namespace H.Core;

public sealed class SuiteServer : IAsyncDisposable
{
    sealed record Request(byte Code,TaskCompletionSource<bool> Ack,long Deadline);
    readonly CancellationTokenSource stop=new();
    readonly ConcurrentDictionary<byte,(int value,long time)> live=new();
    readonly ConcurrentDictionary<byte,TaskCompletionSource<Request>> waiting=new();
    readonly ConcurrentDictionary<int,Task> handlers=new();
    readonly string pipeName;
    readonly Func<bool> enabled;
    readonly bool startRelays;
    readonly Func<long> presenceTime;
    public SuiteServer():this(Bus.Name,()=>Bus.Enabled,true){}
    internal SuiteServer(string pipeName,Func<bool> enabled,bool startRelays=false,Func<long>? presenceTime=null){this.pipeName=pipeName;this.enabled=enabled;this.startRelays=startRelays;this.presenceTime=presenceTime??(()=>Environment.TickCount64);}
    Task? accept;
    int serial;
    public bool Running=>accept is {IsCompleted:false} && !stop.IsCancellationRequested;
    (byte id,int value)[] CurrentPresence(){
        long now=presenceTime();
        return live.OrderBy(x=>x.Key).Where(x=>now>=x.Value.time && now-x.Value.time<16000 && Bus.ValidPresence(x.Key,x.Value.value))
            .Select(x=>(x.Key,x.Key is 2 or 3 or 4?x.Value.value:0)).ToArray();
    }
    public string Summary()=>Bus.FormatSummary(CurrentPresence());
    byte[] EncodePresence(){
        var snapshot=CurrentPresence();
        var bytes=new byte[2+snapshot.Length*5];
        bytes[0]=1;bytes[1]=(byte)snapshot.Length;
        for(int i=0;i<snapshot.Length;i++){bytes[2+i*5]=snapshot[i].id;BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(3+i*5,4),snapshot[i].value);}
        return bytes;
    }
    NamedPipeServerStream Open(bool first)=>new(pipeName,PipeDirection.InOut,32,PipeTransmissionMode.Byte,
        PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly|(first?PipeOptions.FirstPipeInstance:0));
    ManagedDownloadPipe? musicRelay, downloadRelay; DownloadCenterPipe? downloadCenterRelay;
    public void Start(){
        if(accept!=null)throw new InvalidOperationException("Create a new server instance.");
        var pipe=Open(true);
        if(startRelays){musicRelay=ManagedDownloadPipe.Relay(true);downloadRelay=ManagedDownloadPipe.Relay(false);downloadCenterRelay=DownloadCenterPipe.Relay();}
        accept=Task.Run(()=>Accept(pipe));
    }
    async Task Accept(NamedPipeServerStream next){
        try{
            while(!stop.IsCancellationRequested){
                await next.WaitForConnectionAsync(stop.Token);
                var connected=next;
                while(true){
                    try{next=Open(false);break;}
                    catch(IOException){await Task.Delay(100,stop.Token);}
                }
                int id=Interlocked.Increment(ref serial);
                var task=Handle(connected);
                handlers[id]=task;
                _=task.ContinueWith(t=>{handlers.TryRemove(id,out _);},TaskScheduler.Default);
            }
        }catch(OperationCanceledException){}finally{next.Dispose();}
    }
    async Task Handle(NamedPipeServerStream pipe){
        using(pipe)
        using(var limit=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
            limit.CancelAfter(3500);
            var token=limit.Token;
            byte[] frame=new byte[6];
            try{
                await pipe.ReadExactlyAsync(frame.AsMemory(),token);
                byte kind=frame[0],id=frame[1];
                int value=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(2));
                bool ok=false;
                if(!enabled())return;
                if(kind==4 && id==0 && value==0){ await pipe.WriteAsync(EncodePresence().AsMemory(),token);return; }
                if(kind==1 && Bus.ValidPresence(id,value)){
                    live[id]=(value,presenceTime());
                    ok=true;
                }else if(kind==2 && id is >=1 and <=6){
                    byte target=(byte)(id<=4?2:3);
                    limit.CancelAfter(2400);
                    var req=new Request(id,new(TaskCreationOptions.RunContinuationsAsynchronously),Environment.TickCount64+1800);
                    while(Environment.TickCount64<req.Deadline){
                        if(waiting.TryRemove(target,out var worker) && worker.TrySetResult(req)){
                            ok=await req.Ack.Task.WaitAsync(token);break;
                        }
                        await Task.Delay(30,token);
                    }
                }else if(kind==3 && id is 2 or 3){
                    var slot=new TaskCompletionSource<Request>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if(!waiting.TryAdd(id,slot)){await Task.Delay(500,token);return;}
                    try{
                        limit.CancelAfter(12000);
                        var req=await slot.Task.WaitAsync(token);
                        if(Environment.TickCount64>req.Deadline||!enabled())return;
                        limit.CancelAfter(2000);
                        frame[0]=req.Code;
                        await pipe.WriteAsync(frame.AsMemory(0,1),token);
                        await pipe.ReadExactlyAsync(frame.AsMemory(0,1),token);
                        ok=frame[0]==1;
                        req.Ack.TrySetResult(ok);
                    }finally{
                        slot.TrySetCanceled();
                        waiting.TryRemove(new KeyValuePair<byte,TaskCompletionSource<Request>>(id,slot));
                    }
                }
                frame[0]=(byte)(ok?1:0);
                await pipe.WriteAsync(frame.AsMemory(0,1),token);
            }catch(Exception e) when(e is OperationCanceledException or IOException or UnauthorizedAccessException){}
        }
    }
    public async ValueTask DisposeAsync(){
        musicRelay?.Dispose();downloadRelay?.Dispose();downloadCenterRelay?.Dispose();
        stop.Cancel();
        if(accept!=null)await accept;
        await Task.WhenAll(handlers.Values);
        live.Clear();stop.Dispose();
    }
}