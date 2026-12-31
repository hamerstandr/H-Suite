using System;
using System.ComponentModel;
namespace TrafficWatch.Services.Detail;

// The original instance is still active until the elevated launch has actually been accepted.
// This helper only sequences an explicit, user-triggered restart; it never opens UAC itself.
internal static class TrafficRestart
{
    internal enum Result { Started, Cancelled, Failed }
    internal static Result Request(Func<bool> launch,Action orderlyExit)
    {
        try { if(!launch())return Result.Failed; }
        catch(Win32Exception ex) when(ex.NativeErrorCode==1223){return Result.Cancelled;}
        catch(Exception ex) when(ex is Win32Exception or InvalidOperationException or System.IO.IOException or UnauthorizedAccessException){return Result.Failed;}
        orderlyExit();
        return Result.Started;
    }
}
