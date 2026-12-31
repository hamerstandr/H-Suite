using H.Core;
if(args.Length==3 && args[0]=="--single-instance-probe"){Environment.ExitCode=SingleInstanceSmoke.Probe(args[1],args[2]);return;}
SingleInstanceSmoke.Run();
foreach(var code in Enumerable.Range(0,256)){
 if(Bus.Valid(true,(byte)code)!=(code>=1 && code<=4)) throw new Exception("Music protocol");
 if(Bus.Valid(false,(byte)code)!=(code==5 || code==6)) throw new Exception("Queue protocol");
}
foreach(var dark in new[]{true,false})
 foreach(var violet in new[]{true,false})
  if(!H.UI.Glass.Surface(dark,violet).IsFrozen) throw new Exception("Brush not frozen");
Console.WriteLine("512 command checks and four theme checks passed");
await RemoteStatusSmoke.Run();
if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true" && Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")=="github-hosted") {
    using var registry=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\HSuite");
    var previous=registry.GetValue("Connect");
    try {
        registry.SetValue("Connect",0);
        if(await Bus.Send(ActionCode.Toggle)) throw new Exception("Opt-out failed");
        registry.SetValue("Connect",1);
        using var stop=new CancellationTokenSource(15000);
        await using var hub=new SuiteServer();
        hub.Start();
        foreach(var name in new[]{"traffic","music-player","download-manager","todo","center","drop","focus","gallery","remote","clipboard","notes","storage"})
            if(!await Bus.Report(name,1)||!hub.Summary().Contains(name))throw new Exception("Missing "+name);
        if(await Bus.Report("music-player",101)||await Bus.Report("unknown",1))throw new Exception("Unexpected registration");
        var media=Bus.Listen(true,c=>c==ActionCode.Toggle,stop.Token);
        var queue=Bus.Listen(false,c=>c==ActionCode.ResumeQueue,stop.Token);
        if(!await Bus.Send(ActionCode.Toggle) || !await Bus.Send(ActionCode.ResumeQueue)) throw new Exception("Pipe round trip failed");
        stop.Cancel();
        await Task.WhenAll(media,queue);
        Console.WriteLine("Current-user command pipes and opt-out passed");
    }finally{
        if(previous==null)registry.DeleteValue("Connect",false);
        else registry.SetValue("Connect",previous);
    }
}