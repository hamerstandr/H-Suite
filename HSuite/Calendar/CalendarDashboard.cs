using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace H.Calendar;

// A local, resolution-independent date/clock banner. The civil Lunar date is
// explicitly approximate and is never used to populate the official occasion catalog.
internal sealed class CalendarDashboard : Border
{
    static readonly string[] Weekdays=["یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه"];
    static readonly string[] GregorianMonths=["ژانویه","فوریه","مارس","آوریل","مه","ژوئن","ژوئیه","اوت","سپتامبر","اکتبر","نوامبر","دسامبر"];
    static readonly string[] LunarMonths=["محرم","صفر","ربیع‌الاول","ربیع‌الثانی","جمادی‌الاول","جمادی‌الثانی","رجب","شعبان","رمضان","شوال","ذی‌القعده","ذی‌الحجه"];
    readonly TextBlock day=Text("",34,true),solar=Text("",18,true),weekday=Text("",14,true),gregorian=Text("",12),lunar=Text("",12),digital=Text("",17,true);
    readonly Dial dial=new();
    DateTime previous=DateTime.MinValue;
    static TextBlock Text(string value,double size,bool bold=false)=>new(){Text=value,FontSize=size,Foreground=Brushes.White,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    internal CalendarDashboard()
    {
        Padding=new Thickness(15,13,15,13);Margin=new Thickness(4);CornerRadius=new CornerRadius(23);BorderThickness=new Thickness(1);
        BorderBrush=SystemParameters.HighContrast?SystemColors.WindowTextBrush:new SolidColorBrush(Color.FromRgb(132,193,224));
        Background=SystemParameters.HighContrast?SystemColors.WindowBrush:new LinearGradientBrush(Color.FromRgb(15,74,127),Color.FromRgb(36,79,146),28);
        FlowDirection=FlowDirection.RightToLeft;
        var root=new Grid();root.ColumnDefinitions.Add(new(){Width=GridLength.Auto});root.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});root.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        var badge=new Border{Width=62,Height=62,CornerRadius=new CornerRadius(31),Background=SystemParameters.HighContrast?SystemColors.HighlightBrush:new SolidColorBrush(Color.FromRgb(227,247,255)),Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center};
        day.Foreground=SystemParameters.HighContrast?SystemColors.HighlightTextBrush:new SolidColorBrush(Color.FromRgb(16,56,89));day.TextAlignment=TextAlignment.Center;badge.Child=day;root.Children.Add(badge);
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)};
        foreach(var t in new[]{weekday,solar,gregorian,lunar}){t.Margin=new Thickness(0,1,0,1);if(SystemParameters.HighContrast)t.Foreground=SystemColors.WindowTextBrush;labels.Children.Add(t);}
        Grid.SetColumn(labels,1);root.Children.Add(labels);
        var clock=new StackPanel{Width=83,VerticalAlignment=VerticalAlignment.Center,FlowDirection=FlowDirection.LeftToRight};
        dial.Width=dial.Height=76;dial.HorizontalAlignment=HorizontalAlignment.Center;clock.Children.Add(dial);
        digital.TextAlignment=TextAlignment.Center;if(SystemParameters.HighContrast)digital.Foreground=SystemColors.WindowTextBrush;clock.Children.Add(digital);
        var timezone=Text("ساعت دستگاه",10);timezone.TextAlignment=TextAlignment.Center;if(SystemParameters.HighContrast)timezone.Foreground=SystemColors.WindowTextBrush;clock.Children.Add(timezone);
        Grid.SetColumn(clock,2);root.Children.Add(clock);
        var identity=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Visibility=Visibility.Collapsed,IsHitTestVisible=false};
        var name=Text("H.Calendar",24,true);name.TextAlignment=TextAlignment.Center;name.FlowDirection=FlowDirection.LeftToRight;
        var subtitle=Text("تقویم و برنامه‌ریزی روزانه",13);subtitle.TextAlignment=TextAlignment.Center;
        if(SystemParameters.HighContrast)name.Foreground=subtitle.Foreground=SystemColors.WindowTextBrush;
        identity.Children.Add(name);identity.Children.Add(subtitle);Grid.SetColumnSpan(identity,3);root.Children.Add(identity);
        SizeChanged+=(_,_)=>identity.Visibility=ActualWidth>=640?Visibility.Visible:Visibility.Collapsed;
        Child=root;Update(DateTime.Now);
    }
    public static string Lunar(DateTime date)
    {
        var hijri=new HijriCalendar{HijriAdjustment=0};
        return CalendarData.Fa(hijri.GetDayOfMonth(date))+" "+LunarMonths[hijri.GetMonth(date)-1]+" "+CalendarData.Fa(hijri.GetYear(date))+" (تقریبی)";
    }
    public void Update(DateTime time)
    {
        if(previous.Date!=time.Date)
        {
            var p=CalendarData.Parts(time);day.Text=CalendarData.Fa(p.Day);weekday.Text=Weekdays[(int)time.DayOfWeek];
            solar.Text=CalendarData.Months[p.Month-1]+" "+CalendarData.Fa(p.Year)+" شمسی";
            gregorian.Text=CalendarData.Fa(time.Day)+" "+GregorianMonths[time.Month-1]+" "+CalendarData.Fa(time.Year)+" میلادی";
            lunar.Text=Lunar(time);lunar.ToolTip="تاریخ قمری محاسباتی؛ ممکن است با رؤیت هلال و تقویم رسمی ایران اختلاف داشته باشد.";
        }
        previous=time;digital.Text=CalendarData.Fa(time.ToString("HH:mm",CultureInfo.InvariantCulture));dial.Time=time;dial.InvalidateVisual();
    }
    sealed class Dial : FrameworkElement
    {
        internal DateTime Time;
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var center=new Point(ActualWidth/2,ActualHeight/2);var radius=Math.Min(center.X,center.Y)-2;
            if(radius<=1)return;
            var ink=SystemParameters.HighContrast?SystemColors.WindowTextBrush:Brushes.White;
            var accent=SystemParameters.HighContrast?SystemColors.HighlightBrush:new SolidColorBrush(Color.FromRgb(164,233,255));
            dc.DrawEllipse(SystemParameters.HighContrast?SystemColors.WindowBrush:new SolidColorBrush(Color.FromArgb(48,255,255,255)),new Pen(ink,1.2),center,radius,radius);
            Point At(double angle,double length)=>new(center.X+Math.Sin(angle)*length,center.Y-Math.Cos(angle)*length);
            for(int i=0;i<12;i++)dc.DrawLine(new Pen(ink,i%3==0?1.7:1),At(i*Math.PI/6,radius*.80),At(i*Math.PI/6,radius*.94));
            void Hand(double value,double total,double length,Brush color,double thickness)
                =>dc.DrawLine(new Pen(color,thickness){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},center,At(value*2*Math.PI/total,length*radius));
            Hand(Time.Hour%12+Time.Minute/60d,12,.50,ink,3);Hand(Time.Minute+Time.Second/60d,60,.72,accent,2.4);Hand(Time.Second,60,.82,accent,1);
            dc.DrawEllipse(ink,null,center,2.6,2.6);
        }
    }
}
