using H.Calendar;
using H.Core;
using System.IO;
void Check(bool c,string name){if(!c)throw new Exception(name);Console.WriteLine("PASS "+name);}
Check(CalendarData.Date(1405,1,1)==new DateTime(2026,3,21),"1405 epoch");
Check(CalendarData.Date(1406,1,1)==new DateTime(2027,3,21),"1406 epoch");
Check(CalendarData.Days(1403,12)==30&&CalendarData.Days(1404,12)==29,"Leap boundary");
for(int year=1403;year<=1407;year++)for(int month=1;month<=12;month++)for(int day=1;day<=CalendarData.Days(year,month);day++)if(CalendarData.Parts(CalendarData.Date(year,month,day))!=(year,month,day))throw new Exception("Roundtrip");
Check(true,"five years all solar days round trip");
Check(CalendarData.Occasions(1405,4,4).Any(x=>x.Holiday&&x.Religious)&&CalendarData.Occasions(1406,3,25).Any(x=>x.Holiday&&x.Religious),"Ashura mapping");
Check(CalendarData.Occasions(1405,3,14).Count()==2,"concurrent national/religious");
Check(!CalendarData.HasOfficialYear(1407)&&!CalendarData.Occasions(1407,5,1).Any(x=>x.Religious),"unknown year no invented lunar dates");
var root=Path.Combine(Path.GetTempPath(),"HCalendar-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
try{
var path=Path.Combine(root,"events.json");var store=new CalendarStore(path);var e=new CalendarEntry(Guid.NewGuid(),CalendarData.Date(1405,10,1),"جلسه","خصوصی",false);
Check(store.Load().Count==0,"new store");store.Save([e]);Check(store.Load().Single()==e,"event persistence");
try{store.Save([e,e]);throw new Exception("duplicate accepted");}catch(InvalidDataException){}Check(store.Load().Single()==e,"duplicate rejected and old file preserved");
var transfer=new CalendarTaskTransfer(1,e.Id,e.Day,e.Title);var handoff=Path.Combine(root,"test.hcalendar.json");transfer.Write(handoff);
Check(CalendarTaskTransfer.Read(handoff)==transfer&&!File.ReadAllText(handoff).Contains("خصوصی"),"handoff roundtrip and no note export");
var book=new ToDoHWork2.WorkBook();
Check(ToDoHWork2.CalendarImport.Add(book,transfer)!=null&&book.Works.Single().Items.Single().Title==e.Title,"ToDo genuine import");
var xml=Path.Combine(root,"todo.xml");ToDoHWork2.WorkBook.Save(book,xml);
var reload=ToDoHWork2.WorkBook.Load<ToDoHWork2.WorkBook>(xml)!;
Check(ToDoHWork2.CalendarImport.Add(reload,transfer)==null&&reload.Works.Single().Items.Count==1,"ToDo replay deduplication survives XML save");
File.WriteAllText(handoff,"{\"Version\":2}");try{CalendarTaskTransfer.Read(handoff);throw new Exception("bad package accepted");}catch(InvalidDataException){}Check(true,"invalid package rejected");
Exception? layoutError=null;
var ui = new System.Threading.Thread(()=>
{
    try
    {
        var app=new System.Windows.Application(); var win=new CalendarWindow(store,false);
        var content=(System.Windows.FrameworkElement)win.Content;
        foreach(var width in new[]{440,940})
        {
            content.Measure(new System.Windows.Size(width-20,510));
            content.Arrange(new System.Windows.Rect(0,0,width-20,510));
            content.UpdateLayout();
            if(content.ActualWidth<=0||content.ActualHeight<=0)throw new Exception("Invalid WPF arrangement");
        }
        win.Close(); app.Shutdown();
    }
    catch(Exception ex){layoutError=ex;}
});
ui.SetApartmentState(System.Threading.ApartmentState.STA);ui.Start();ui.Join();
if(layoutError!=null)throw new Exception("WPF fixture layout",layoutError);
Check(true,"WPF fixture arrange at compact and desktop size");
File.WriteAllText(path,"{broken");try{store.Load();throw new Exception("corrupt accepted");}catch(System.Text.Json.JsonException){}Check(File.ReadAllText(path)=="{broken","corrupt data preserved");
}finally{foreach(var f in Directory.GetFiles(root))File.Delete(f);Directory.Delete(root);}
