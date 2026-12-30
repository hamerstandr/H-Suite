using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using DownloadManagerH.Models;
using DownloadManagerH.Models.Logging;
static class Program {
 [STAThread] static int Main() {
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  int exit=1;
  app.Startup+=async (_,_)=>{
    try{await Run();exit=0;}catch(Exception e){Console.Error.WriteLine(e.GetType().Name+": "+e.Message);}
    finally{app.Shutdown();}
  };
  app.Run();return exit;
 }
 static async Task Run(){
  // New temporary application name: never use the installed user's downloads or token.
  DownloadManagerH.App.appName="HSuite-BridgeQA-"+Guid.NewGuid().ToString("N");
  Settings.MonitorClipboard=false;
  await MediaChecks.Run();
  Settings.PluginApiToken=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
  Settings.DefaultDownloadPath=Path.Combine(Settings.DataDirectory,"downloads");
  Settings.AddDownloadsDirectly=true;
  var logger=LoggerFactory.CreateMemoryLogger();
  using var manager=new DownloadManagerH.Models.DownloadManager(logger);
  // Avoid the installed bridge's port. Bind only to the loopback interface.
  using var probe=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);
  probe.Start();
  var port=((IPEndPoint)probe.LocalEndpoint).Port;
  probe.Stop();
  using var server=new PluginApiServer(manager,logger,port,"127.0.0.1");
  await server.Start();
  using var client=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){BaseAddress=new Uri($"http://127.0.0.1:{port}/"),Timeout=TimeSpan.FromSeconds(15)};
  async Task Check(Task<HttpResponseMessage> task,HttpStatusCode expected){
    using var r=await task;if(r.StatusCode!=expected)throw new Exception("HTTP "+(int)r.StatusCode+" expected "+(int)expected);
  }
  await Check(client.GetAsync("status/"),HttpStatusCode.Unauthorized);
  client.DefaultRequestHeaders.Add("X-DMH-Api-Token","wrong");
  await Check(client.GetAsync("status/"),HttpStatusCode.Unauthorized);
  client.DefaultRequestHeaders.Remove("X-DMH-Api-Token");
  client.DefaultRequestHeaders.Add("X-DMH-Api-Token",Settings.PluginApiToken);
  using(var response=await client.GetAsync("status/")) {response.EnsureSuccessStatusCode(); using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());if(json.RootElement.GetProperty("status").GetString()!="running")throw new Exception("status response");}
  StringContent Json(string body)=>new(body,Encoding.UTF8,"application/json");
  await Check(client.PostAsync("add/",Json("{\"links\":[{\"url\":\"http://127.0.0.1/private\"}]}")),HttpStatusCode.BadRequest);
  await Check(client.PostAsync("add/",Json("{\"links\":[{\"url\":\"https://example.com/fixture.zip\",\"headers\":{\"Authorization\":\"fake-test-value\"}}]}")),HttpStatusCode.BadRequest);
  using(var response=await client.PostAsync("add/",Json("{\"links\":[{\"url\":\"https://example.com/fixture.zip\"}]}"))){
    response.EnsureSuccessStatusCode();using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    if(!json.RootElement.GetProperty("success").GetBoolean()||json.RootElement.GetProperty("addedCount").GetInt32()!=1||manager.Downloads.Count!=1)throw new Exception("queue");
  }
  await MediaChecks.Review(port, manager);
  // Queue-only: no real download or network destination accessed.
  Console.WriteLine("PASS actual loopback authentication, credential rejection, public URL queue and status; isolated fixture");
 }
}
