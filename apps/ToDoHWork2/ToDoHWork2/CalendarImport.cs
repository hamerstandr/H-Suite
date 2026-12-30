using System;
using System.Linq;
using H.Core;
namespace ToDoHWork2;
public static class CalendarImport
{
    public static bool AlreadyImported(WorkBook book,Guid id) => book.Works.SelectMany(x=>x.Items).Any(x=>x.CalendarEventId==id.ToString("D"));
    public static Tasks? Add(WorkBook book,CalendarTaskTransfer transfer)
    {
        if(!transfer.IsValid || AlreadyImported(book,transfer.EventId))return null;
        var inbox=book.Works.FirstOrDefault(x=>x.IsCalendarInbox);
        if(inbox==null){inbox=book.Add("رویدادهای تقویم");inbox.IsCalendarInbox=true;}
        inbox.Items.Add(new Task{Title=transfer.Title,Date=transfer.Date,CalendarEventId=transfer.EventId.ToString("D"),Complte=false});
        return inbox;
    }
}
