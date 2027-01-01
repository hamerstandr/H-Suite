using System;

namespace H.Center;

// The historical PhoneDownloads flag covered fewer actions. Never migrate
// it to this wider mode: a separate explicit local approval is required.
internal static class DownloadApprovalPolicy
{
    internal static bool Full( ReconnectGrant? grant,string? pairedDevice,bool active,bool downloadScope)
        =>active&&downloadScope&&grant is {Downloads:true,FullDownloadsApproved:true}&&
            pairedDevice!=null&&string.Equals(pairedDevice,grant.Device,StringComparison.Ordinal);
    internal static bool CanSkip( ReconnectGrant? grant,string? pairedDevice,bool active,bool downloadScope,string action)
        =>Full(grant,pairedDevice,active,downloadScope)&&action is
            ("dc_enqueue" or "dc_receive" or "dc_stream" or "dc_pause" or "dc_resume" or "dc_rename" or "dc_remove" or "dc_delete");
    internal static bool CanStartManager(ReconnectGrant? grant,string? pairedDevice,bool active,bool downloadScope,bool busEnabled)
        =>busEnabled&&Full(grant,pairedDevice,active,downloadScope);
    internal static ReconnectGrant? ChangeMode(ReconnectGrant? grant,bool full,bool localApproved,bool networkActive)
        =>grant is {Downloads:true}&&localApproved&&(!full||networkActive)?
            grant with{PhoneDownloads=false,FullDownloadsApproved=full,Generation=Guid.NewGuid().ToString("N")}:null;
}

internal static class ClipboardApprovalPolicy
{
    internal static bool Full(ReconnectGrant? grant,string? pairedDevice,bool active,bool clipboardScope)
        =>active&&clipboardScope&&grant is {Clipboard:true,FullClipboardApproved:true}&&
            pairedDevice!=null&&string.Equals(pairedDevice,grant.Device,StringComparison.Ordinal);
    internal static bool CanSkip(ReconnectGrant? grant,string? pairedDevice,bool active,bool clipboardScope,string action)
        =>Full(grant,pairedDevice,active,clipboardScope)&&action is ("read" or "write");
    internal static ReconnectGrant? ChangeMode(ReconnectGrant? grant,bool full,bool localApproved,bool networkActive)
        =>grant is {Clipboard:true}&&localApproved&&(!full||networkActive)?
            grant with{FullClipboardApproved=full,Generation=Guid.NewGuid().ToString("N")}:null;
}