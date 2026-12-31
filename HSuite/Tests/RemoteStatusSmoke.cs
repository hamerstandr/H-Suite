#nullable enable
using H.Core;
using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.Principal;

internal static class RemoteStatusSmoke
{
    private static void Check(bool condition,string message){if(!condition)throw new Exception("Remote status fixture: "+message);}
    static byte[] Frame(byte kind,byte id,int value){var frame=new byte[6];frame[0]=kind;frame[1]=id;BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(2),value);return frame;}
    static byte[] Entry(byte id,int value){var bytes=new byte[5];bytes[0]=id;BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(1),value);return bytes;}
    internal static async Task Run()
    {
        // A unique same-account test pipe; no Registry, existing H Suite server,
        // media, filesystem, clipboard, pairing, device or LAN access.
        string pipe="HSuite.RemoteStatus.QA."+Guid.NewGuid().ToString("N");
        int allow=1;long tick=20000;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var fixture=new SuiteServer(pipe,()=>Volatile.Read(ref allow)==1,false,()=>Interlocked.Read(ref tick));
        fixture.Start();
        async Task<byte> Ack(byte type,byte id,int value)
        {
            using var client=new NamedPipeClientStream(".",pipe,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly,TokenImpersonationLevel.Identification);
            await client.ConnectAsync(1000,timeout.Token);
            await client.WriteAsync(Frame(type,id,value),timeout.Token);
            var ack=new byte[1];await client.ReadExactlyAsync(ack,timeout.Token);return ack[0];
        }
        async Task<string?> Read()=>await Bus.ReadSummaryFromAsync(pipe,timeout.Token);
        Check(await Read()=="","fresh empty snapshot");
        for(byte id=0;id<Bus.Ids.Length;id++)
            Check(await Ack(1,id,id==2?75:id==3?8:id==4?4:1)==1,"known app publisher "+id);
        var summary=await Read();
        Check(summary==fixture.Summary(),"summary equality with local dashboard");
        Check(summary!.Split(Environment.NewLine).Length==Bus.Ids.Length,"all known status publishers");
        Check(summary.Contains("music-player  ·  75%")&&summary.Contains("download-manager  ·  8 downloads")&&summary.Contains("todo  ·  4 notebooks")&&summary.Contains("calendar  ·  online"),"expected bounded metrics");
        Check(await Ack(1,255,1)==0&&await Ack(1,2,101)==0&&await Ack(1,3,-1)==0&&await Ack(4,1,0)==0&&await Ack(4,0,1)==0,"malformed reports and status requests rejected");
        Check(await Read()==summary,"malformed requests did not modify status");
        Check(Bus.DecodeSummary(new byte[0])==""&&Bus.DecodeSummary(Entry(2,75))=="music-player  ·  75%","binary parser valid");
        Check(Bus.DecodeSummary(new byte[1])==null&&Bus.DecodeSummary(Entry(255,1))==null&&Bus.DecodeSummary(Entry(2,101))==null&&Bus.DecodeSummary(Entry(1,-1))==null&&Bus.DecodeSummary(Entry(1,1))==null&&Bus.DecodeSummary(Entry(1,1000001))==null,"binary parser invalid data");
        Check(Bus.DecodeSummary(Entry(2,1).Concat(Entry(2,2)).ToArray())==null,"duplicate publisher");
        Check(Bus.DecodeSummary(new byte[(Bus.Ids.Length+1)*5])==null,"oversized publisher count");
        Check(await Ack(1,2,100)==1 && (await Read())!.Contains("music-player  ·  100%"),"latest report replaces prior value");
        Interlocked.Add(ref tick,15999);Check((await Read())!.Split(Environment.NewLine).Length==Bus.Ids.Length,"still fresh at 15999ms");Interlocked.Increment(ref tick);
        Check(await Read()=="","expired status removed");
        Interlocked.Exchange(ref allow,0);
        Check(await Read()==null,"opt-out rejects status query");
        Check(await Bus.ReadSummaryFromAsync(pipe+".missing",timeout.Token)==null,"missing endpoint fails closed");
        Console.WriteLine("PASS isolated read-only app summary: all 13 publishers, dashboard equivalence, bounded metrics, malformed/duplicate/oversized request rejection, stale expiry, opt-out and missing endpoint");
    }
}