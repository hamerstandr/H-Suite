using System.Diagnostics;
using TrafficWatch.Services.Detail;
using Result = TrafficWatch.Services.Detail.StartupDeadline.Result;

static void Assert(bool value, string name)
{
    if (!value) throw new Exception("FAIL " + name);
    Console.WriteLine("PASS " + name);
}
int orderlyExits=0;
Assert(await TrafficRestart.RequestAsync(()=>throw new System.ComponentModel.Win32Exception(1223),()=>Task.FromResult(true),()=>orderlyExits++)==TrafficRestart.Result.Cancelled && orderlyExits==0,"UAC cancellation retains primary and never exits");
Assert(await TrafficRestart.RequestAsync(()=>false,()=>Task.FromResult(true),()=>orderlyExits++)==TrafficRestart.Result.Failed && orderlyExits==0,"failed restart retains primary");
Assert(await TrafficRestart.RequestAsync(()=>true,()=>Task.FromResult(false),()=>orderlyExits++)==TrafficRestart.Result.Failed && orderlyExits==0,"replacement not prepared retains primary");
Assert(await TrafficRestart.RequestAsync(()=>true,()=>Task.FromResult(true),()=>orderlyExits++)==TrafficRestart.Result.Started && orderlyExits==1,"accepted restart calls orderly exit once, no premature lock release");
using var success = new CancellationTokenSource();
Assert(await StartupDeadline.RunAsync(() => { }, TimeSpan.FromSeconds(1), success) == Result.Ready, "successful initialization");
using var failure = new CancellationTokenSource();
Assert(await StartupDeadline.RunAsync(() => throw new InvalidOperationException(), TimeSpan.FromSeconds(1), failure) == Result.Failed, "driver/addon exception visible");
using var blocked = new ManualResetEventSlim(false);
using var exited = new ManualResetEventSlim(false);
using var timeout = new CancellationTokenSource();
int calls = 0;
bool background = false;
var watch = Stopwatch.StartNew();
var task = StartupDeadline.RunAsync(() =>
{
    Interlocked.Increment(ref calls);
    background = Thread.CurrentThread.IsBackground;
    blocked.Wait();
    exited.Set();
}, TimeSpan.FromMilliseconds(180), timeout);
Assert(await task == Result.TimedOut, "hung native initialization timed out");
Assert(watch.Elapsed < TimeSpan.FromSeconds(2) && timeout.IsCancellationRequested, "bounded deadline and cancellation");
Assert(calls == 1 && background, "exactly one background worker");
blocked.Set();
Assert(exited.Wait(TimeSpan.FromSeconds(2)), "late worker finishes without changing outcome");
Assert(await task == Result.TimedOut, "late completion cannot publish readiness");
using var closing = new CancellationTokenSource();
using var started = new ManualResetEventSlim(false);
using var release = new ManualResetEventSlim(false);
using var closed = new ManualResetEventSlim(false);
var pending = StartupDeadline.RunAsync(() => { started.Set(); release.Wait(); closed.Set(); }, TimeSpan.FromSeconds(10), closing);
Assert(started.Wait(TimeSpan.FromSeconds(2)), "close test worker started");
closing.Cancel();
Assert(await pending == Result.Cancelled, "window exit cancels promptly");
release.Set();
Assert(closed.Wait(TimeSpan.FromSeconds(2)), "cancelled worker can return safely");
Console.WriteLine("Startup deadline tests complete. Native driver not invoked.");
var statusPath = Path.Combine(Path.GetTempPath(), "traffic-startup-test-" + Guid.NewGuid().ToString("N") + ".txt");
try
{
    var status = new StartupStatus(statusPath);
    status.Phase("npcap-enumeration", "enumerated=2");
    status.Error("access-denied");
    status.Finish("Failed");
    var report = File.ReadAllText(statusPath);
    Assert(report.Contains("phase=npcap-enumeration") && report.Contains("result=Failed") &&
        report.Contains("detail=enumerated=2;error=access-denied"), "diagnostic keeps failed phase and allowlisted category");
    status.Phase("late-driver-return", "opened=1");
    status.Finish("Ready");
    Assert(File.ReadAllText(statusPath) == report, "final status cannot be overwritten by late worker");
}
finally { File.Delete(statusPath); }
// Real high-traffic sampling cannot flood the desktop. No notifications unless opted in.
const long Fast = 3 * 1024 * 1024;
var quiet = new TrafficAlertLimiter();
Assert(Enumerable.Range(0, 600).All(i => !quiet.Observe(Fast + i, 1000, i * 1000L, false)), "default quiet across 600 escalating traffic samples");
var low = new TrafficAlertLimiter();
Assert(Enumerable.Range(0, 30).All(i => !low.Observe(128 * 1024, 1000, i * 1000L, true)), "small transfers never notify");
var peaks = new TrafficAlertLimiter();
Assert(!peaks.Observe(Fast, 1000, 0, true) && !peaks.Observe(Fast, 1000, 1000, true) && peaks.Observe(Fast, 1000, 2000, true), "one alert after sustained three-second traffic");
Assert(Enumerable.Range(3, 700).All(i => !peaks.Observe(Fast, 1000, i * 1000L, true)), "continuous peak never repeats even after cooldown");
var cooldown = new TrafficAlertLimiter();
Assert(!cooldown.Observe(Fast, 1000, 0, true) && !cooldown.Observe(Fast, 1000, 1000, true) && cooldown.Observe(Fast, 1000, 2000, true), "first opt-in peak");
Assert(!cooldown.Observe(0, 1000, 3000, true) && !cooldown.Observe(Fast, 1000, 4000, true) && !cooldown.Observe(Fast, 1000, 5000, true) && !cooldown.Observe(Fast, 1000, 6000, true), "rearmed burst during cooldown suppressed");
Assert(!cooldown.Observe(0, 1000, 601000, true) && !cooldown.Observe(Fast, 1000, 602000, true) && !cooldown.Observe(Fast, 1000, 603000, true) && cooldown.Observe(Fast, 1000, 604000, true), "new sustained burst after ten minutes permitted");
var invalid = new TrafficAlertLimiter();
Assert(!invalid.Observe(Fast, 0, 0, true) && !invalid.Observe(Fast, double.NaN, 1000, true) && !invalid.Observe(Fast * 8, 8000, 9000, true), "invalid or delayed sampling ignored");
Assert(!invalid.Observe(Fast * 5, 5000, 14000, true), "one delayed sample cannot trigger alert");
Assert(!invalid.Observe(Fast, 1000, 15000, false), "turning off alert stops notifications immediately");

var connectionCases = new[] { (false,false,false,ConnectivityLevel.Disconnected),
    (true,false,false,ConnectivityLevel.LocalNetwork), (true,true,false,ConnectivityLevel.Intranet),
    (true,false,true,ConnectivityLevel.Internet), (true,true,true,ConnectivityLevel.Internet),
    (false,true,true,ConnectivityLevel.Disconnected) };
foreach(var (link,domestic,global,expected) in connectionCases)
    Assert(ConnectivityMonitor.Classify(link,domestic,global)==expected,"connection classification "+expected);
Assert(ConnectivityMonitor.Classify(null,false,false)==ConnectivityLevel.Checking,"unknown adapter state is not reported disconnected");
Assert(!ConnectivityMonitor.IsReachableStatus(System.Net.HttpStatusCode.OK,true) &&
    ConnectivityMonitor.IsReachableStatus(System.Net.HttpStatusCode.NoContent,true) &&
    !ConnectivityMonitor.IsReachableStatus(System.Net.HttpStatusCode.Forbidden,false),
    "validated status and access failures");
int probes=0;
Task<bool> FakeProbe(string url,bool strict,CancellationToken ct) { Interlocked.Increment(ref probes); return Task.FromResult(url.Contains("nic.ir")); }
Assert(await ConnectivityMonitor.CheckAsync(()=>false,FakeProbe,CancellationToken.None)==ConnectivityLevel.Disconnected && probes==0,"offline does not probe servers");
Assert(await ConnectivityMonitor.CheckAsync(()=>true,FakeProbe,CancellationToken.None)==ConnectivityLevel.Intranet && probes==4,"domestic only despite international failure");
int linkChecks=0;
Assert(await ConnectivityMonitor.CheckAsync(()=>++linkChecks==1,FakeProbe,CancellationToken.None)==ConnectivityLevel.Disconnected,"link loss during probe overrides stale success");
using(var cancelledConnection = new CancellationTokenSource())
{
    cancelledConnection.Cancel();
    try { await ConnectivityMonitor.CheckAsync(()=>true,FakeProbe,cancelledConnection.Token); throw new Exception("not cancelled"); }
    catch(OperationCanceledException) { Assert(true,"cancelled before outbound probe"); }
}
Assert(Enum.GetValues<ConnectivityLevel>().Select(s=>ConnectivityMonitor.Label(s)).Distinct().Count()==5,"distinct Persian labels");
Assert(ConnectivityMonitor.CanStartCapture(0,false) && !ConnectivityMonitor.CanStartCapture(0,true) && !ConnectivityMonitor.CanStartCapture(0,null) && ConnectivityMonitor.CanStartCapture(1,true),"disconnected startup allowed without hiding capture failure");
if(args.Contains("--live-connection")) Console.WriteLine("LIVE "+await ConnectivityMonitor.CheckAsync(CancellationToken.None));