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
var qom=CalendarPrayerTimes.Calculate(new DateTime(2026,12,31),CalendarPrayerTimes.Cities[0]);
Check(qom.Select(CalendarPrayerTimes.Display).SequenceEqual(new[]{"۰۵:۴۴","۰۷:۱۳","۱۲:۰۹","۱۷:۰۵","۱۷:۲۵","۲۳:۲۵"}),"Qom offline Tehran method fixed-day fixture (Android reference)");
foreach(var city in CalendarPrayerTimes.Cities)foreach(var date in new[]{new DateTime(2026,1,1),new DateTime(2026,6,21),new DateTime(2026,12,31)})
{
    var times=CalendarPrayerTimes.Calculate(date,city);
    if(times.Any(x=>!x.HasValue)||times.Zip(times.Skip(1)).Any(pair=>pair.First>=pair.Second))throw new Exception("Invalid prayer times "+city.Name);
}
Check(true,"31 cities and seasonal ordering, no invalid or missing solar times");
Check(CalendarPrayerTimes.Display(null)=="—","missing prayer time never invented");
// Reminder and widget settings remain independent of events and disabled on first use.
Check(CalendarPrayerTimes.Cities.Length==31&&CalendarPrayerTimes.Cities.Select(c=>c.Name).Distinct().Count()==31,"all 31 province capitals");
var iranCivilDay=CalendarPrayerTimes.IranDate(new DateTimeOffset(2026,12,30,21,30,0,TimeSpan.Zero));
Check(iranCivilDay==new DateTime(2026,12,31),"Iran civil day across UTC midnight");
Check(CalendarPrayerTimes.IranLocal(new DateTimeOffset(2026,6,21,12,0,0,TimeSpan.Zero))?.Offset==TimeSpan.FromMinutes(210),"current Iran summer offset without invented DST");
var reminderCity=CalendarPrayerTimes.Cities[0];var dawn=qom[0]!.Value;
var engine=new PrayerReminderEngine();
Check(engine.Advance(dawn.AddSeconds(-5),reminderCity,true,1).Count==0,"startup no catch-up");
Check(engine.Advance(dawn.AddSeconds(1),reminderCity,true,1).Single().Index==0,"selected dawn alert exact time");
Check(engine.Advance(dawn.AddSeconds(3),reminderCity,true,1).Count==0,"alert once per occurrence");
engine.Advance(dawn.AddSeconds(-4),reminderCity,true,1);
Check(engine.Advance(dawn.AddSeconds(2),reminderCity,true,1).Count==0,"clock rollback cannot duplicate alert");
var asleep=new PrayerReminderEngine();asleep.Advance(dawn.AddMinutes(-5),reminderCity,true,1);
Check(asleep.Advance(dawn.AddMinutes(1),reminderCity,true,1).Count==0,"sleep gap skips stale reminder");
var disabled=new PrayerReminderEngine();disabled.Advance(dawn.AddSeconds(-1),reminderCity,false,7);
Check(disabled.Advance(dawn.AddSeconds(1),reminderCity,false,7).Count==0&&disabled.Advance(dawn.AddSeconds(2),reminderCity,true,7).Count==0,"notification off and enable no stale reminder");
var masked=new PrayerReminderEngine();masked.Advance(dawn.AddSeconds(-2),reminderCity,true,2);
Check(masked.Advance(dawn.AddSeconds(2),reminderCity,true,2).Count==0,"unselected dawn not notified");
var switched=new PrayerReminderEngine();switched.Advance(dawn.AddSeconds(-1),reminderCity,true,7);
Check(switched.Advance(dawn.AddSeconds(1),CalendarPrayerTimes.Cities[1],true,7).Count==0,"city change resets baseline");
Check(CalendarPrayerTimes.Next(dawn.AddSeconds(-1),reminderCity)?.Index==0,"next time uses same calculation and city");
Check(!PrayerAudioPath.IsLocal(@"\\server\audio.mp3")&&!PrayerAudioPath.IsLocal("https://example.com/a.mp3")&&!PrayerAudioPath.IsLocal(@"C:\temp\x.exe")&&PrayerAudioPath.IsLocal(@"C:\Music\test.wav"),"local audio path only");
var transition=new PrayerReminderEngine();transition.Reset(dawn.AddSeconds(-2),reminderCity,true,1);
Check(transition.Advance(dawn.AddSeconds(1),reminderCity,true,1).Count==1,"baseline established at actual activation");
transition.Reset(dawn.AddSeconds(-4),reminderCity,false,1);transition.Reset(dawn.AddSeconds(-1),reminderCity,true,1);
Check(transition.Advance(dawn.AddSeconds(1),reminderCity,true,1).Count==0,"explicit reset still retains deduplication across opt-out/re-enable");
var root=Path.Combine(Path.GetTempPath(),"HCalendar-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
try{
var settingsPath=Path.Combine(root,"prayer-settings.json");var reminderStore=new CalendarReminderStore(settingsPath);
var emptyReminder=reminderStore.Load();Check(!emptyReminder.AlertsEnabled&&!emptyReminder.AudioEnabled&&!emptyReminder.WidgetEnabled,"default widget/voice/alerts off");
reminderStore.Save(emptyReminder with { City="تهران",WidgetEnabled=true,WidgetPinned=true,WidgetX=123,WidgetY=456,Volume=.4,PrayerMask=5,AudioFile=@"C:\Music\test.wav",AudioEnabled=true });
var reloadReminder=reminderStore.Load();Check(reloadReminder.City=="تهران"&&reloadReminder.WidgetEnabled&&reloadReminder.WidgetPinned&&reloadReminder.WidgetX==123&&reloadReminder.Volume==.4&&reloadReminder.PrayerMask==5&&reloadReminder.AudioEnabled,"widget and prayer preferences persist");
var stopOnFailure=(reloadReminder with {AlertsEnabled=true}).ApplyUnsavedOptOut(reloadReminder with {AlertsEnabled=false,AudioEnabled=false,WidgetEnabled=false,PrayerMask=0,Volume=0});
Check(!stopOnFailure.AlertsEnabled&&!stopOnFailure.AudioEnabled&&!stopOnFailure.WidgetEnabled&&stopOnFailure.PrayerMask==0&&stopOnFailure.Volume==0,"failed persistence still honours runtime opt-out");
var invalidReminder=(reloadReminder with {City="invalid",AudioFile="https://example.org/a.mp3",Volume=double.NaN,WidgetX=double.PositiveInfinity,PrayerMask=255}).Validated();
Check(invalidReminder.City=="قم"&&invalidReminder.AudioFile==""&&!invalidReminder.AudioEnabled&&invalidReminder.Volume==.65&&invalidReminder.WidgetX==null&&invalidReminder.PrayerMask==7,"invalid preferences safe fallback");
var localAudio=Path.Combine(root,"fixture.wav");File.WriteAllBytes(localAudio,[0,1,2,3]);Check(PrayerAudioPath.IsPlayable(localAudio),"small explicit local media path accepted for decoder");
var targetFolder=Path.Combine(root,"audio-target");var linkFolder=Path.Combine(root,"audio-link");Directory.CreateDirectory(targetFolder);File.WriteAllBytes(Path.Combine(targetFolder,"test.wav"),[0,1]);
try{try{Directory.CreateSymbolicLink(linkFolder,targetFolder);Check(!PrayerAudioPath.IsPlayable(Path.Combine(linkFolder,"test.wav")),"nested linked media path rejected");}catch(Exception ex) when(ex is UnauthorizedAccessException or IOException){Console.WriteLine("SKIP linked path fixture: symlink privilege unavailable");}}
finally{if(Directory.Exists(linkFolder))Directory.Delete(linkFolder);File.Delete(Path.Combine(targetFolder,"test.wav"));Directory.Delete(targetFolder);}
File.WriteAllText(settingsPath,"{broken");Check(!reminderStore.Load().AlertsEnabled&&File.ReadAllText(settingsPath)=="{broken","invalid reminder settings preserved and alarms off");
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
// Generated structural fixture (not copied from a third-party calendar).
var stamp=new DateTimeOffset(2026,12,30,12,0,0,TimeSpan.Zero);
var html=new System.Text.StringBuilder("<input id=\"year\" value=\"1405\">");
for(int m=1;m<=12;m++)for(int d=1;d<=12;d++){
    var h=d<=2||(m==1&&d<=4||m==1&&d==12);
    html.Append($"<div class=\"Yr-jba_root\"><span class=\"Yr-jba_root__date{(h?" Yr-jba_root__date__holiday":"")}\">{d}<!-- --> <!-- -->{(m==5?"اَمرداد":CalendarData.Months[m-1])}</span><span class=\"Yr-jba_root__event{(h?" Yr-jba_root__event__holiday":"")}\"><span class=\"oeYmpW_title   \">آزمون {m}-{d}</span></span>{(d==2?"<span class=\"Yr-jba_root__otherBase \">[ ۲ محرم ]</span>":"")}</div>");
}
html.Append("<div class=\"Yr-jba_root\"><span class=\"Yr-jba_root__date Yr-jba_root__date__holiday\">13<!-- --> <!-- -->فروردین</span><span class=\"Yr-jba_root__event Yr-jba_root__event__holiday\"><span class=\"oeYmpW_title   \">آزمون ۱۳</span></span></div>");
var snapshot=AnnualOccasionCrawler.Parse(html.ToString(),1405,stamp);
Check(snapshot.Events.Length==145&&snapshot.Events.Count(x=>x.Religious)==12&&snapshot.Events.Any(x=>x.Month==5&&x.Day==2&&x.Religious),"crawler parses 12 months and holidays");
void Reject(string body,int year,string name){try{AnnualOccasionCrawler.Parse(body,year,stamp);throw new Exception("accepted bad input");}catch(InvalidDataException){}Check(true,name);}
Reject(html.ToString(),1406,"reject wrong year");
Reject("<html>challenge page</html>",1405,"reject blocked source");
Reject(html.ToString().Replace("Yr-jba_root__event","changed"),1405,"reject source layout change");
Reject(html.ToString().Replace("13<!-- --> <!-- -->فروردین","32<!-- --> <!-- -->فروردین"),1405,"reject impossible date");
Reject(html.ToString().Replace("Yr-jba_root__event__holiday","ordinary"),1405,"reject missing holiday anchors");
var cache=new OccasionCache(store.OccasionsFolder);
Check(cache.Due(1405,stamp)&&cache.AutoEnabled,"first refresh due and enabled");
cache.Save(snapshot,stamp);
Check(cache.Load(1405,stamp)!.Events.SequenceEqual(snapshot.Events)&&!cache.Due(1405,stamp),"snapshot persistence and refresh throttle");
Check(cache.Due(1405,stamp.AddHours(25))&&cache.Load(1406,stamp)==null,"expired snapshot retained, years isolated");
try{cache.Save(snapshot with {Events=[]},stamp);throw new Exception("bad snapshot saved");}catch(InvalidDataException){}
Check(cache.Load(1405,stamp)!.Events.Length==145&&store.Load().Single()==e,"invalid refresh preserves cache and personal entries");
cache.AutoEnabled=false;Check(!new OccasionCache(store.OccasionsFolder).AutoEnabled,"auto setting persisted");cache.AutoEnabled=true;
var cachePath=Path.Combine(store.OccasionsFolder,"occasions-1405.json");File.WriteAllText(cachePath,"{broken");Check(cache.Load(1405,stamp)==null,"corrupt cache falls back");
cache.Save(snapshot,stamp);
if(args.Contains("--live")){
    var live=AnnualOccasionCrawler.FetchAsync(DateTimeOffset.UtcNow,CancellationToken.None).GetAwaiter().GetResult();
    Check(live.Events.Length>=120,"live annual source validated");
    Console.WriteLine($"LIVE year={live.Year} events={live.Events.Length} religious={live.Events.Count(x=>x.Religious)} holidays={live.Events.Count(x=>x.Holiday)}");
    if(live.Year==1405) Check(live.Events.Any(x=>x.Month==4&&x.Day==4&&x.Religious&&x.Holiday)&&live.Events.Any(x=>x.Month==5&&x.Day==13&&x.Religious&&x.Holiday),"live Ashura and Arbaeen dates");
    cache.Save(live,DateTimeOffset.UtcNow);Check(cache.Load(live.Year,DateTimeOffset.UtcNow)!.Events.Length==live.Events.Length&&store.Load().Single()==e,"live data cache and private records separate");
}
foreach(var f in Directory.GetFiles(store.OccasionsFolder))File.Delete(f);Directory.Delete(store.OccasionsFolder);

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
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var workspace=(System.Windows.Controls.Grid)typeof(CalendarWindow).GetField("workspace",flags)!.GetValue(win)!;
        var editor=(System.Windows.Controls.Border)typeof(CalendarWindow).GetField("editorCard",flags)!.GetValue(win)!;
        foreach(var width in new[]{440,940})
        {
            win.SetResponsiveLayout(width);
            content.Measure(new System.Windows.Size(width-20,510));content.Arrange(new System.Windows.Rect(0,0,width-20,510));content.UpdateLayout();
            if(workspace.ColumnDefinitions.Count!=(width>=780?2:1)||System.Windows.Controls.Grid.GetRow(editor)!=(width>=780?0:1))throw new Exception("Responsive grid invalid");
            if(workspace.ActualWidth>width||editor.ActualWidth<=0)throw new Exception("Responsive grid overflow");
        }
        var dayGrid=(System.Windows.Controls.Primitives.UniformGrid)typeof(CalendarWindow).GetField("cards",flags)!.GetValue(win)!;
        var buttons=dayGrid.Children.OfType<System.Windows.Controls.Button>().ToArray();
        if(buttons.Length<29||buttons.Length>31||buttons.Any(b=>b.ActualWidth<25))throw new Exception("Day cells inaccessible");
        var selectedButton=buttons.Single(b=>ReferenceEquals(b.FindResource("PrimaryBrush"),b.Background));
        foreach(var rgb in new[]{"#32CFC2","#C195FF"})
        {
            var accent=new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(rgb));win.Resources["PrimaryBrush"]=accent;
            if(!ReferenceEquals(selectedButton.Background,accent)||CalendarVisuals.Contrast(CalendarVisuals.DeepInk,rgb)<4.5)throw new Exception("Theme accent or contrast");
        }
        if(CalendarVisuals.Contrast(CalendarVisuals.Ink,"#25394C")<4.5||CalendarVisuals.Contrast(CalendarVisuals.HolidayInk,"#512D45")<4.5)throw new Exception("Glass text contrast");
        if(CalendarVisuals.DayBackground(false,true,true)!="CalendarToday"||CalendarVisuals.DayInk(false,true)!="CalendarHolidayInk")throw new Exception("Today/holiday state");
        var titleBox=(System.Windows.Controls.TextBox)typeof(CalendarWindow).GetField("title",flags)!.GetValue(win)!;
        var noteBox=(System.Windows.Controls.TextBox)typeof(CalendarWindow).GetField("note",flags)!.GetValue(win)!;
        titleBox.Text="در حال ویرایش";noteBox.Text="یادداشت ذخیره نشده";
        typeof(CalendarWindow).GetMethod("Render",flags|System.Reflection.BindingFlags.DeclaredOnly,null,[typeof(bool)],null)!.Invoke(win,[true]);
        if(titleBox.Text!="در حال ویرایش"||noteBox.Text!="یادداشت ذخیره نشده")throw new Exception("Refresh cleared draft editor");
        var national=(System.Windows.Controls.CheckBox)typeof(CalendarWindow).GetField("national",flags)!.GetValue(win)!;
        national.IsChecked=false;national.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if(titleBox.Text!="در حال ویرایش"||noteBox.Text!="یادداشت ذخیره نشده")throw new Exception("Occasion filter cleared draft editor");
        if(!(bool)typeof(CalendarWindow).GetMethod("HasDraft",flags)!.Invoke(win,null)!)throw new Exception("Unsaved draft not detected");
        var export=Environment.GetEnvironmentVariable("HSUITE_CALENDAR_LAYOUT_OUTPUT");
        if(!string.IsNullOrEmpty(export))
        {
            Directory.CreateDirectory(export);
            foreach(var width in new[]{440,940})
            {
                win.SetResponsiveLayout(width);
                content.Measure(new System.Windows.Size(width-20,510));
                content.Arrange(new System.Windows.Rect(0,0,width-20,510));content.UpdateLayout();
                var image=new System.Windows.Media.Imaging.RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                image.Render(content);
                var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
                using var f=File.Create(Path.Combine(export,$"layout-{width}.png"));png.Save(f);
            }
        }
        var widget=new PrayerWidgetWindow(new CalendarReminderSettings{WidgetPinned=true},()=>{},()=>{},_=>{},(_,_)=>{});
        widget.Update(new DateTimeOffset(2026,12,31,9,0,0,TimeSpan.Zero),CalendarPrayerTimes.Cities[1]);
        var widgetContent=(System.Windows.FrameworkElement)widget.Content;
        widgetContent.Measure(new System.Windows.Size(324,1000));widgetContent.Arrange(new System.Windows.Rect(0,0,324,widgetContent.DesiredSize.Height));widgetContent.UpdateLayout();
        if(!widget.Topmost||widget.ShowInTaskbar||widgetContent.ActualWidth>324||widgetContent.ActualHeight<=0||widgetContent.ActualHeight>700)throw new Exception("Widget layout or pin invalid");
        var widgetText=typeof(PrayerWidgetWindow).GetField("city",flags)!.GetValue(widget) as System.Windows.Controls.TextBlock;
        if(widgetText==null||!widgetText.Text.Contains("تهران"))throw new Exception("Widget city did not update");
        // The fixture intentionally generated an unsaved draft above. Clear the synthetic editor before teardown so no interactive confirmation can block CI.
        typeof(CalendarWindow).GetMethod("Clear",flags)!.Invoke(win,null);
        widget.Close();win.Close(); app.Shutdown();
    }
    catch(Exception ex){layoutError=ex;}
});
ui.SetApartmentState(System.Threading.ApartmentState.STA);ui.Start();ui.Join();
if(layoutError!=null)throw new Exception("WPF fixture layout",layoutError);
Check(true,"WPF calendar compact/desktop and movable widget arrangement, selected city, pin, accent and contrast");Check(true,"refresh preserves unsaved draft");
File.WriteAllText(path,"{broken");try{store.Load();throw new Exception("corrupt accepted");}catch(System.Text.Json.JsonException){}Check(File.ReadAllText(path)=="{broken","corrupt data preserved");
}finally{foreach(var f in Directory.GetFiles(root))File.Delete(f);Directory.Delete(root);}
