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
// Windows integration pure/synthetic fixture: no real tray, audio, calendar account, or user settings.
{
    Check(EventReminderTime.TryMinute("۰۹:۳۰",out var iranMinute)&&iranMinute==570&&EventReminderTime.TryMinute("٠٩:٣٠",out var arabicMinute)&&arabicMinute==570&&!EventReminderTime.TryMinute("24:00",out _)&&!EventReminderTime.TryMinute("09:60",out _),"event reminder Persian/Arabic time parsing and invalid input");
    var localZone=TimeZoneInfo.CreateCustomTimeZone("Fixture Iran",TimeSpan.FromMinutes(210),"Fixture Iran","Fixture Iran");
    var eventDay=new DateTime(2026,12,31);
    var instance=new CalendarEntry(Guid.NewGuid(),eventDay,"رویداد نمونه","یادداشت خصوصی",false);
    var noteEntry=new CalendarEntry(Guid.NewGuid(),eventDay,"یادداشت","خصوصی",true);
    var scheduled=EventReminderTime.Resolve(eventDay,570,localZone)!.Value;
    Check(scheduled==new DateTimeOffset(2026,12,31,6,0,0,TimeSpan.Zero),"local Windows event reminder UTC conversion");
    var opts=new WindowsCalendarPreferences{RemindersEnabled=true,Reminders=[new(instance.Id,570),new(noteEntry.Id,570),new(Guid.NewGuid(),570)]}.Validated();
    Check(!new WindowsCalendarPreferences().TrayEnabled&&!new WindowsCalendarPreferences().RemindersEnabled&&!new WindowsCalendarPreferences().ShowTitles,"Windows integration and private title preview off by default");
    var runtime=new EventReminderRuntime();
    Check(runtime.Tick(scheduled,localZone,[instance,noteEntry],opts).Count==0,"inactive lifecycle does not emit reminders");
    runtime.Start(scheduled.AddSeconds(-3),localZone,opts);
    var due=runtime.Tick(scheduled.AddSeconds(1),localZone,[instance,noteEntry],opts);
    Check(due.Count==1&&due[0].Entry.Id==instance.Id,"active lifecycle fires saved event once, ignores notes and missing ids");
    int sends=0;bool saved=false;
    var failedDelivery=EventReminderRuntime.Deliver(due[0],opts,_=>false,_=>{sends++;return true;});
    Check(failedDelivery.Status==EventDeliveryStatus.SaveFailed&&sends==0,"failed delivery ledger prevents actual notify");
    var submitted=EventReminderRuntime.Deliver(due[0],opts,_=>{saved=true;return true;},_=>{if(!saved)throw new Exception("Notify before ledger");sends++;return true;});
    Check(submitted.Status==EventDeliveryStatus.Submitted&&sends==1&&submitted.Preferences.Delivered.Contains(due[0].Key),"durable ledger before native notification");
    var repeat=EventReminderRuntime.Deliver(due[0],submitted.Preferences,_=>true,_=>{sends++;return true;});
    Check(repeat.Status==EventDeliveryStatus.AlreadyRecorded&&sends==1,"duplicate native submission blocked");
    var suppressed=EventReminderRuntime.Deliver(due[0],opts,_=>true,_=>false);
    Check(suppressed.Status==EventDeliveryStatus.Suppressed&&suppressed.Preferences.Delivered.Contains(due[0].Key),"suppressed notification recorded without retry burst");
    runtime.ResetClock(scheduled.AddSeconds(-2),localZone,opts);
    Check(runtime.Tick(scheduled.AddSeconds(2),localZone,[instance],opts).Count==0,"clock rollback does not duplicate event");
    runtime.Shutdown();Check(!runtime.Active&&runtime.Tick(scheduled.AddSeconds(3),localZone,[instance],opts).Count==0,"shutdown stops reminder runtime");
    var restarted=new EventReminderRuntime();restarted.Start(scheduled.AddSeconds(-2),localZone,submitted.Preferences);
    Check(restarted.Tick(scheduled.AddSeconds(2),localZone,[instance],submitted.Preferences).Count==0,"persisted ledger survives lifecycle restart");
    var resumed=new EventReminderRuntime();resumed.Start(scheduled.AddMinutes(-10),localZone,opts);
    Check(resumed.Tick(scheduled.AddMinutes(1),localZone,[instance],opts).Count==0,"sleep gap does not replay old event");
    resumed.ResetClock(scheduled.AddMinutes(-1),localZone,opts);resumed.ResetClock(scheduled.AddMinutes(1),localZone,opts);
    Check(resumed.Tick(scheduled.AddMinutes(2),localZone,[instance],opts).Count==0,"resume reset does not replay skipped event");
    var alternateZone=TimeZoneInfo.CreateCustomTimeZone("Fixture Changed",TimeSpan.FromHours(4),"Fixture Changed","Fixture Changed");
    resumed.Start(scheduled.AddSeconds(-2),localZone,opts);
    Check(resumed.Tick(scheduled.AddSeconds(2),alternateZone,[instance],opts).Count==0,"time zone transition resets instead of firing");
    var start=TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1,1,1,2,0,0),3,8);
    var stop=TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1,1,1,2,0,0),11,1);
    var rule=TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2026,1,1),new DateTime(2026,12,31),TimeSpan.FromHours(1),start,stop);
    var dst=TimeZoneInfo.CreateCustomTimeZone("Fixture DST",TimeSpan.FromHours(-5),"DST","DST","DST daylight",[rule]);
    Check(EventReminderTime.Resolve(new DateTime(2026,3,8),150,dst)==null,"invalid DST clock hour skipped");
    Check(EventReminderTime.Resolve(new DateTime(2026,11,1),90,dst)==new DateTimeOffset(2026,11,1,5,30,0,TimeSpan.Zero),"ambiguous DST hour uses first occurrence");
    var spring=instance with {Day=new DateTime(2026,3,8)};var springPrefs=opts with {Reminders=[new(instance.Id,180)]};
    var springTime=EventReminderTime.Resolve(spring.Day,180,dst)!.Value;var dstRuntime=new EventReminderRuntime();dstRuntime.Start(springTime.AddSeconds(-2),dst,springPrefs);
    Check(dstRuntime.Tick(springTime.AddSeconds(2),dst,[spring],springPrefs).Count==1,"valid first minute after natural DST transition delivered");
    var privateOff=(opts with {TrayEnabled=true,ShowTitles=true}).ApplyUnsavedOptOut(opts with {RemindersEnabled=false,Reminders=[],ShowTitles=false});
    Check(!privateOff.TrayEnabled&&!privateOff.RemindersEnabled&&!privateOff.ShowTitles&&privateOff.Reminders.Count==0,"failed settings save still applies local opt-out");
    var subject=instance with {Title="رویداد, تقویم; "+new string('آ',100)+"\\ پایان"};
    var ical=CalendarIcs.Export(subject,new DateTimeOffset(2026,12,31,0,0,0,TimeSpan.Zero));
    var unfolded=ical.Replace("\r\n ","");
    Check(unfolded.Contains("BEGIN:VCALENDAR")&&unfolded.Contains("DTSTART;VALUE=DATE:20261231")&&unfolded.Contains("DTEND;VALUE=DATE:20270101")&&unfolded.Contains(instance.Id.ToString("N")+"@hsuite.local"),"ICS all-day date and stable UID");
    Check(unfolded.Contains("رویداد\\, تقویم\\;")&&!ical.Contains(instance.Note)&&ical.Split("\r\n").All(line=>System.Text.Encoding.UTF8.GetByteCount(line)<=75),"ICS RFC 5545 escaping and UTF-8 line folding, private note absent");
    var wire=CalendarIcs.Export(instance with {Title="آغاز\\پایان\n"+string.Concat(Enumerable.Repeat("😀",30))},new DateTimeOffset(2026,12,31,3,30,0,TimeSpan.FromMinutes(210)));
    var wireUnfold=wire.Replace("\r\n ","");
    Check(wireUnfold.Contains("DTSTAMP:20261231T000000Z")&&wire.EndsWith("\r\n")&&!wire.Replace("\r\n","").Contains('\n')&&!wire.Replace("\r\n","").Contains('\r')&&wireUnfold.Contains("آغاز\\\\پایان\\n")&&wireUnfold.Contains("😀")&&wire.Split("\r\n").All(line=>System.Text.Encoding.UTF8.GetByteCount(line)<=75),"ICS exact UTC timestamp, CRLF, backslash/newline escaping and supplementary Unicode fold");
    try{CalendarIcs.Export(noteEntry,DateTimeOffset.UtcNow);throw new Exception("Note exported");}catch(InvalidDataException){}
    Check(true,"ICS refuses a private note");
}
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
var winPrefsPath=Path.Combine(root,"windows-integration.json");var winPrefsStore=new WindowsCalendarPreferenceStore(winPrefsPath);
var fixtureId=Guid.NewGuid();var fixtureKey=fixtureId.ToString("N")+"|20261231|600";
var startPrefs=winPrefsStore.Load();Check(!startPrefs.TrayEnabled&&!startPrefs.RemindersEnabled&&startPrefs.Delivered.Count==0,"new Windows prefs safe defaults");
winPrefsStore.Save(startPrefs with {TrayEnabled=true,RemindersEnabled=true,ShowTitles=true,Reminders=[new(fixtureId,600)],Delivered=[fixtureKey]});
var storedPrefs=winPrefsStore.Load();Check(storedPrefs.TrayEnabled&&storedPrefs.RemindersEnabled&&storedPrefs.ShowTitles&&storedPrefs.Reminders.Single().Minute==600&&storedPrefs.Delivered.Single()==fixtureKey,"Windows reminder settings and ledger atomic persistence");
File.WriteAllText(winPrefsPath,"{broken");Check(!winPrefsStore.Load().RemindersEnabled&&File.ReadAllText(winPrefsPath)=="{broken","corrupt Windows settings preserve file and disable reminders");
var raceEntry=new CalendarEntry(fixtureId,new DateTime(2026,12,31),"آزمون اتمی","خصوصی",false);
var raceOcc=new EventReminderOccurrence(raceEntry,600,new DateTimeOffset(2026,12,31,6,30,0,TimeSpan.Zero));
var racePrefs=new WindowsCalendarPreferences{RemindersEnabled=true,Reminders=[new(fixtureId,600)]};
var racePath=Path.Combine(root,"race-reminders.json");var raceStore=new WindowsCalendarPreferenceStore(racePath);
raceStore.Save(racePrefs);
var taskA=Task.Run(()=>new WindowsCalendarPreferenceStore(racePath).RecordDelivery(raceOcc,racePrefs));
var taskB=Task.Run(()=>new WindowsCalendarPreferenceStore(racePath).RecordDelivery(raceOcc,racePrefs));Task.WaitAll(taskA,taskB);
Check(new[]{taskA.Result.Status,taskB.Result.Status}.Count(s=>s==EventDeliveryStatus.Recorded)==1&&new[]{taskA.Result.Status,taskB.Result.Status}.Count(s=>s==EventDeliveryStatus.AlreadyRecorded)==1,"cross-instance ledger read/check/write serialized");
raceStore.Save(racePrefs);Check(raceStore.Load().Delivered.Contains(raceOcc.Key),"settings writes preserve concurrent delivery ledger");
raceStore.Save(racePrefs with {RemindersEnabled=false});
var nextOcc=raceOcc with {Entry=raceEntry with {Day=raceEntry.Day.AddDays(1)}};
int nativeSends=0;var stale=EventReminderRuntime.DeliverAtomic(nextOcc,racePrefs,raceStore.RecordDelivery,(_,_)=>{nativeSends++;return true;});
Check(stale.Status==EventDeliveryStatus.Suppressed&&nativeSends==0,"stale concurrent opt-in cannot submit after saved opt-out");
File.WriteAllText(winPrefsPath,new string('x',256*1024+1));Check(!winPrefsStore.Load().RemindersEnabled&&new FileInfo(winPrefsPath).Length==256*1024+1,"oversized Windows preferences rejected without rewriting");
var oversized=winPrefsStore.RecordDelivery(raceOcc,racePrefs);Check(oversized.Status==EventDeliveryStatus.SaveFailed,"corrupt delivery ledger fails closed");
var icsFile=Path.Combine(root,"fixture.ics");File.WriteAllText(icsFile,CalendarIcs.Export(raceEntry,DateTimeOffset.UtcNow),new System.Text.UTF8Encoding(false));
Check(File.ReadAllBytes(icsFile).Take(3).SequenceEqual(new byte[]{66,69,71}),"ICS file bytes UTF-8 without BOM");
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
        var windows=(CalendarWindowsIntegration)typeof(CalendarWindow).GetField("windowsIntegration",flags)!.GetValue(win)!;
        var expander=(System.Windows.Controls.Expander)windows.Panel;expander.IsExpanded=true;
        win.SetResponsiveLayout(440);content.Measure(new System.Windows.Size(420,510));content.Arrange(new System.Windows.Rect(0,0,420,510));content.UpdateLayout();
        if(windows.IsActive||expander.ActualWidth<=0||expander.ActualWidth>440)throw new Exception("Windows integration fixture side effects or layout");
        var eventPicker=(System.Windows.Controls.ComboBox)typeof(CalendarWindowsIntegration).GetField("picker",flags)!.GetValue(windows)!;
        var eventTime=(System.Windows.Controls.TextBox)typeof(CalendarWindowsIntegration).GetField("time",flags)!.GetValue(windows)!;
        var eventSave=(System.Windows.Controls.Button)typeof(CalendarWindowsIntegration).GetField("save",flags)!.GetValue(windows)!;
        var eventRemove=(System.Windows.Controls.Button)typeof(CalendarWindowsIntegration).GetField("remove",flags)!.GetValue(windows)!;
        if(eventPicker.Items.Count==0||eventPicker.SelectedItem==null)throw new Exception("Saved event picker missing");
        eventTime.Text="۰۸:۳۰";var titleCheck=(System.Windows.Controls.CheckBox)typeof(CalendarWindowsIntegration).GetField("titlesCheck",flags)!.GetValue(windows)!;titleCheck.IsChecked=true;titleCheck.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));if(eventTime.Text!="۰۸:۳۰")throw new Exception("Title visibility changed the time draft");
        eventSave.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        var fixturePrefs=(WindowsCalendarPreferences)typeof(CalendarWindowsIntegration).GetField("prefs",flags)!.GetValue(windows)!;
        if(fixturePrefs.Reminders.Single().Minute!=510||windows.IsActive)throw new Exception("Synthetic reminder UI failed or activated live");
        eventRemove.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if(((WindowsCalendarPreferences)typeof(CalendarWindowsIntegration).GetField("prefs",flags)!.GetValue(windows)!).Reminders.Count!=0)throw new Exception("Remove reminder UI failed");
        eventTime.Text="۰۸:۳۰";eventSave.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        var dataField=typeof(CalendarWindow).GetField("entries",flags)!;var before=(List<CalendarEntry>)dataField.GetValue(win)!;dataField.SetValue(win,new List<CalendarEntry>());
        windows.ReconcileEntries();
        if(((WindowsCalendarPreferences)typeof(CalendarWindowsIntegration).GetField("prefs",flags)!.GetValue(windows)!).Reminders.Count!=0)throw new Exception("Deleted event reminder remained hidden");
        dataField.SetValue(win,before);windows.RefreshEntries();
        windows.Dispose();windows.Dispose();if(windows.IsActive)throw new Exception("Idempotent feature shutdown");
        // Fake native adapter exercises live lifecycle and delivery without shell/audio/user profile access.
        var fakeFolder=Path.Combine(root,"fake-native");Directory.CreateDirectory(fakeFolder);
        try{
            var fakeStore=new CalendarStore(Path.Combine(fakeFolder,"events.json"));
            var fakeEntry=new CalendarEntry(Guid.NewGuid(),new DateTime(2026,12,31),"PRIVATE_TITLE_FIXTURE","PRIVATE_NOTE_FIXTURE",false);fakeStore.Save([fakeEntry]);
            var fakePrefsStore=new WindowsCalendarPreferenceStore(Path.Combine(fakeFolder,"windows-integration.json"));
            var fakePrefs=new WindowsCalendarPreferences{TrayEnabled=true,RemindersEnabled=true,Reminders=[new(fakeEntry.Id,600)]};fakePrefsStore.Save(fakePrefs);
            FixtureCalendarTray? fakeTray=null;int clockResetCount=0;
            var fakeWindow=new System.Windows.Window{ShowInTaskbar=false,ShowActivated=false,Opacity=0};
            var fakeIntegration=new CalendarWindowsIntegration(fakeWindow,fakeStore,()=>new List<CalendarEntry>{fakeEntry},true,()=>clockResetCount++,
                (restore,reminders,hide,exit)=>fakeTray=new FixtureCalendarTray(restore,reminders,hide,exit),false);
            fakeWindow.Content=fakeIntegration.Panel;fakeWindow.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.FrameworkElement.LoadedEvent));
            if(!fakeIntegration.IsActive||fakeTray==null)throw new Exception("Fake tray lifecycle activation failed");
            var rt=(EventReminderRuntime)typeof(CalendarWindowsIntegration).GetField("runtime",flags)!.GetValue(fakeIntegration)!;
            var fakeDue=EventReminderTime.Resolve(fakeEntry.Day,600,TimeZoneInfo.Local)!.Value;
            rt.ResetClock(fakeDue.AddSeconds(-2),TimeZoneInfo.Local,fakePrefs);
            typeof(CalendarWindowsIntegration).GetMethod("Tick",flags)!.Invoke(fakeIntegration,[fakeDue.AddSeconds(1)]);
            var liveStatus=(System.Windows.Controls.TextBlock)typeof(CalendarWindowsIntegration).GetField("status",flags)!.GetValue(fakeIntegration)!;
            if(fakeTray.Notifications!=1||fakeTray.ShowTitle||liveStatus.Text.Contains("PRIVATE_TITLE_FIXTURE")||!fakePrefsStore.Load().Delivered.Any())throw new Exception("Synthetic native delivery or private title failed");
            typeof(CalendarWindowsIntegration).GetMethod("QueueClockReset",flags)!.Invoke(fakeIntegration,null);
            fakeWindow.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
            if(clockResetCount!=1)throw new Exception("Synthetic Windows clock-reset callback failed");
            fakeTray.Exit();if(fakeIntegration.IsActive||!fakeTray.Disposed)throw new Exception("Tray exit did not shut down lifecycle");
            var failingWindow=new System.Windows.Window{ShowInTaskbar=false,ShowActivated=false,Opacity=0};
            var failing=new CalendarWindowsIntegration(failingWindow,fakeStore,()=>new List<CalendarEntry>{fakeEntry},true,()=>{},
                (_,_,_,_)=>throw new InvalidOperationException("Synthetic tray failure"),false);
            failingWindow.Content=failing.Panel;failingWindow.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.FrameworkElement.LoadedEvent));
            var failureStatus=(System.Windows.Controls.TextBlock)typeof(CalendarWindowsIntegration).GetField("status",flags)!.GetValue(failing)!;
            if(!failureStatus.Text.Contains("در دسترس نیست"))throw new Exception("Tray failure masked by success status");
            failingWindow.Close();if(failing.IsActive)throw new Exception("Failure lifecycle did not close");
        }finally{foreach(var f in Directory.GetFiles(fakeFolder))File.Delete(f);Directory.Delete(fakeFolder);}
        // The fixture intentionally generated an unsaved draft above. Clear the synthetic editor before teardown so no interactive confirmation can block CI.
        typeof(CalendarWindow).GetMethod("Clear",flags)!.Invoke(win,null);
        widget.Close();win.Close(); app.Shutdown();
    }
    catch(Exception ex){layoutError=ex;}
});
ui.SetApartmentState(System.Threading.ApartmentState.STA);ui.Start();ui.Join();
if(layoutError!=null)throw new Exception("WPF fixture layout",layoutError);
Check(true,"WPF calendar compact/desktop and movable widget arrangement, selected city, pin, accent and contrast");Check(true,"refresh preserves unsaved draft");Check(true,"WPF reminder controls register/remove/reconcile synthetic event, preserve draft, compact layout and shutdown without live tray");Check(true,"fake native tray startup, privacy, delivery ledger, clock reset, failure status and exit lifecycle");
File.WriteAllText(path,"{broken");try{store.Load();throw new Exception("corrupt accepted");}catch(System.Text.Json.JsonException){}Check(File.ReadAllText(path)=="{broken","corrupt data preserved");
}finally{foreach(var f in Directory.GetFiles(root))File.Delete(f);Directory.Delete(root);}

sealed class FixtureCalendarTray(Action restore,Action reminders,Action hide,Action exit) : ICalendarTrayAdapter
{
    public Action Restore {get;}=restore;public Action Reminders {get;}=reminders;public Action Hide {get;}=hide;public Action Exit {get;}=exit;
    public bool Disposed {get;private set;}public bool ShowTitle {get;private set;}public int Notifications {get;private set;}
    public void SetDate(DateTime day){}
    public bool Notify(EventReminderOccurrence occurrence,bool showTitle){if(Disposed)return false;Notifications++;ShowTitle=showTitle;return true;}
    public void Dispose()=>Disposed=true;
}
