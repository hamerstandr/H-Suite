using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace TrafficWatch.Services.Detail
{
    internal static class StartupDeadline
    {
        internal enum Result { Ready, Failed, TimedOut, Cancelled }

        internal static async Task<Result> RunAsync(Action initialize, TimeSpan timeout, CancellationTokenSource cancellation)
        {
            var completed = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            var worker = new Thread(() =>
            {
                try
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                    initialize();
                    completed.TrySetResult(cancellation.IsCancellationRequested ? Result.Cancelled : Result.Ready);
                }
                catch (OperationCanceledException) { completed.TrySetResult(Result.Cancelled); }
                catch (Exception ex)
                {
                    Trace.TraceError("TrafficWatch startup worker: {0}", ex.GetType().Name);
                    completed.TrySetResult(Result.Failed);
                }
            }) { IsBackground = true, Name = "TrafficWatch startup" };
            worker.Start();
            using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
            var deadline = Task.Delay(timeout, timeoutCancellation.Token);
            if (await Task.WhenAny(completed.Task, deadline) == completed.Task)
            {
                timeoutCancellation.Cancel();
                return cancellation.IsCancellationRequested ? Result.Cancelled : await completed.Task;
            }
            if (cancellation.IsCancellationRequested) return Result.Cancelled;
            cancellation.Cancel();
            return Result.TimedOut;
        }
    }
}