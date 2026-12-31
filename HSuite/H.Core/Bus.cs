using Microsoft.Win32;
using System.IO.Pipes;
using System.Security.Principal;
using System.Buffers.Binary;

namespace H.Core;

public enum ActionCode : byte { Toggle=1, Next, Previous, Stop, PauseQueue, ResumeQueue }

public static class Bus
{
    const string Key = @"HKEY_CURRENT_USER\Software\HSuite";
    internal static string Name => "HSuite.Hub.v2."+WindowsIdentity.GetCurrent().User!.Value;
    public static bool Enabled => Registry.GetValue(Key, "Connect", 0) is 1;
    public static void SetEnabled(bool value)=>Registry.SetValue(Key,"Connect",value ? 1:0);
    public static bool Violet => Registry.GetValue(Key, "Violet", 0) is 1;
    public static void SetViolet(bool value) => Registry.SetValue(Key, "Violet", value ? 1 : 0);
    public static bool Valid(bool music, byte code) => music ? code is >=1 and <=4 : code is 5 or 6;
    internal static readonly string[] Ids={"center","traffic","music-player","download-manager","todo","focus","notes","storage","drop","clipboard","gallery","remote","calendar"};
    static NamedPipeClientStream Open()=>new(".",Name,PipeDirection.InOut,
        PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly,TokenImpersonationLevel.Identification);

    public static Task<bool> Send(ActionCode code)=>Exchange(2,(byte)code,0,CancellationToken.None);
    public static Task<bool> Report(string id,int value,CancellationToken stop=default)
    {
        int index=Array.IndexOf(Ids,id);
        return index<0?Task.FromResult(false):Exchange(1,(byte)index,value,stop);
    }

    // Read-only, account-local status query. Null means disabled or unavailable;
    // an empty string is a valid snapshot with no current app reports.
    public static async Task<string?> ReadSummaryAsync(CancellationToken stop=default) { if(!Enabled)return null;var summary=await ReadSummaryFromAsync(Name,stop).ConfigureAwait(false);return Enabled?summary:null; }

    internal static async Task<string?> ReadSummaryFromAsync(string pipeName,CancellationToken stop=default)
    {
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(3500);
            using var pipe=new NamedPipeClientStream(".",pipeName,PipeDirection.InOut,
                PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly,TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(850,timeout.Token).ConfigureAwait(false);
            await pipe.WriteAsync(new byte[]{4,0,0,0,0,0},timeout.Token).ConfigureAwait(false);
            var header=new byte[2];
            await pipe.ReadExactlyAsync(header.AsMemory(),timeout.Token).ConfigureAwait(false);
            if(header[0]!=1||header[1]>Ids.Length)return null;
            var payload=new byte[header[1]*5];
            await pipe.ReadExactlyAsync(payload.AsMemory(),timeout.Token).ConfigureAwait(false);
            return DecodeSummary(payload);
        }catch(Exception e) when(e is IOException or OperationCanceledException or TimeoutException or UnauthorizedAccessException){return null;}
    }
    internal static bool ValidPresence(byte id,int value)=>id<Ids.Length&&value>=0&&value<=(id==2?100:1000000);
    internal static string? DecodeSummary(byte[] payload)
    {
        if(payload.Length%5!=0||payload.Length/5>Ids.Length)return null;
        var values=new List<(byte id,int value)>();
        var seen=new HashSet<byte>();
        for(int offset=0;offset<payload.Length;offset+=5){
            byte id=payload[offset];
            int value=BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset+1,4));
            if(!ValidPresence(id,value)||(id is not (2 or 3 or 4)&&value!=0)||!seen.Add(id))return null;
            values.Add((id,value));
        }
        return FormatSummary(values);
    }
    internal static string FormatSummary(IEnumerable<(byte id,int value)> values)=>string.Join(Environment.NewLine,
        values.OrderBy(x=>x.id).Select(x=>Ids[x.id]+(x.id switch{
            2=>"  ·  "+x.value+"%",3=>"  ·  "+x.value+" downloads",
            4=>"  ·  "+x.value+" notebooks",_=>"  ·  online"})));
    // Fixed six-byte frames. No arbitrary paths, command strings or program names.
    static async Task<bool> Exchange(byte kind,byte id,int value,CancellationToken stop)
    {
        if(!Enabled)return false;
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(3500);
            using var pipe=Open();
            await pipe.ConnectAsync(850,timeout.Token).ConfigureAwait(false);
            byte[] frame={kind,id,0,0,0,0};
            BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(2),value);
            await pipe.WriteAsync(frame.AsMemory(),timeout.Token).ConfigureAwait(false);
            await pipe.ReadExactlyAsync(frame.AsMemory(0,1),timeout.Token).ConfigureAwait(false);
            return frame[0]==1;
        }catch(Exception e) when(e is IOException or OperationCanceledException or TimeoutException or UnauthorizedAccessException){return false;}
    }

    // Clients initiate all connections. Await continuations return to the WPF caller.
    public static async Task Listen(bool music,Func<ActionCode,bool> execute,CancellationToken stop)
    {
        while(!stop.IsCancellationRequested)
        {
            try{
                if(!Enabled){await Task.Delay(1500,stop);continue;}
                using var pipe=Open();
                using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop);
                deadline.CancelAfter(16000);
                await pipe.ConnectAsync(900,deadline.Token);
                byte[] frame={3,(byte)(music?2:3),0,0,0,0};
                await pipe.WriteAsync(frame.AsMemory(),deadline.Token);
                await pipe.ReadExactlyAsync(frame.AsMemory(0,1),deadline.Token);
                if(frame[0]==0)continue;
                bool ok=Enabled && !stop.IsCancellationRequested && Valid(music,frame[0]) && execute((ActionCode)frame[0]);
                frame[0]=(byte)(ok?1:0);
                await pipe.WriteAsync(frame.AsMemory(0,1),deadline.Token);
                // Keep the connection alive until the central service reads the acknowledgement.
                await pipe.ReadExactlyAsync(frame.AsMemory(0,1),deadline.Token);
            }catch(OperationCanceledException) when(stop.IsCancellationRequested){return;}
            catch(Exception e){
                System.Diagnostics.Debug.WriteLine(e.GetType().Name);
                try{await Task.Delay(1300,stop);}catch(OperationCanceledException){return;}
            }
        }
    }
}
