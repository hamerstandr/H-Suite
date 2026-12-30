using System.Diagnostics;
using TrafficWatch.Services.Detail;
using Result = TrafficWatch.Services.Detail.StartupDeadline.Result;

static void Assert(bool value, string name)
{
    if (!value) throw new Exception("FAIL " + name);
    Console.WriteLine("PASS " + name);
}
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