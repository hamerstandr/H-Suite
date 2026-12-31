using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Arc=System.Windows.Shapes.Path;

namespace H.Center;

public sealed class Storage : Window
{
    readonly Canvas rings=new(){Width=300,Height=300,FlowDirection=FlowDirection.LeftToRight};
    readonly WrapPanel crumbs=new();
    readonly TextBlock summary=Label("برای بررسی حجم، یک پوشه انتخاب کنید. فایل‌ها فقط خواندنی هستند.");
    readonly DataGrid table=new();
    readonly ComboBox filter=new(){MinWidth=150,Height=34,Margin=new Thickness(4)};
    readonly Button back=new(),stop=new(),choose=new();
    readonly TextBlock capacity=Label("");
    readonly ProgressBar usedBar=new(){Height=7,Minimum=0,Maximum=100,Visibility=Visibility.Collapsed};
    readonly ProgressBar progress=new(){Height=4,Visibility=Visibility.Collapsed,IsIndeterminate=true};
    readonly Grid workspace=new();
    readonly Viewbox chart=new(){Stretch=Stretch.Uniform,MaxHeight=400,Margin=new Thickness(6)};
    DiskNode? current;
    StorageScan.Snapshot? snapshot;
    CancellationTokenSource? active;
    bool closed;
    static TextBlock Label(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,Foreground=CenterChrome.Text,Margin=new Thickness(5),VerticalAlignment=VerticalAlignment.Center};
    static Brush Tint(string hex)=>SystemParameters.HighContrast?SystemColors.WindowTextBrush:new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    static readonly string[] FolderPalette={"#55C9DE","#A9DC76","#E999AF","#71ABE8","#D5A7F5","#72D4B3","#E3BC73"};
    static Brush Tone(DiskNode node,int branch)
        => Tint(node.Folder?FolderPalette[branch%FolderPalette.Length]:node.Bytes>=100*1024*1024?"#FFC369":"#BAA7FF");
    void SetCapacity(string path)
    {
        try{
            var drive=new DriveInfo(Path.GetPathRoot(path)!);
            if(!drive.IsReady || drive.DriveType is DriveType.Network or DriveType.CDRom){capacity.Text="";usedBar.Visibility=Visibility.Collapsed;return;}
            long total=drive.TotalSize, free=drive.AvailableFreeSpace;
            if(total<=0) return;
            long used=Math.Max(0,total-free);
            capacity.Text=$"{drive.Name}   \u0622\u0632\u0627\u062f: {DiskNode.Format(free)}   |   \u062d\u062c\u0645 \u062f\u0631\u0627\u06cc\u0648: {DiskNode.Format(total)}";
            capacity.FlowDirection=FlowDirection.LeftToRight;
            usedBar.Value=Math.Clamp(100d*used/total,0,100);usedBar.Visibility=Visibility.Visible;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException){
            capacity.Text="";usedBar.Visibility=Visibility.Collapsed;
        }
    }
    internal record Entry(string Path,long Bytes);
    internal static (long files,long bytes,int skipped,Entry[] largest) Scan(string root,CancellationToken cancel)
    {
        var data=StorageScan.Read(root,cancel);
        return(data.Files,data.Root.Bytes,data.Skipped,StorageScan.Files(data.Root).OrderByDescending(x=>x.Bytes)
            .Take(100).Select(n=>new Entry(n.FullPath,n.Bytes)).ToArray());
    }

    public Storage()
    {
        CenterChrome.Window(this,"storage");
        Title="فضای دیسک • H.Storage";Width=980;Height=680;MinWidth=420;MinHeight=420;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var shell=new DockPanel{Margin=new Thickness(14)};
        Content=shell;
        void Top(UIElement item){DockPanel.SetDock(item,Dock.Top);shell.Children.Add(item);}
        Top(CenterChrome.Heading("storage","فضای دیسک",22));
        var actions=new WrapPanel{Margin=new Thickness(0,6,0,0)};
        Top(actions);
        void Add(Button b,string title,string key){
            IconKit.Decorate(b,key,title,20);b.Margin=new Thickness(3);b.Padding=new Thickness(9,5,9,5);actions.Children.Add(b);
        }
        Add(choose,"انتخاب پوشه یا درایو","storage");Add(back,"بازگشت","back");Add(stop,"توقف","stop");
        back.IsEnabled=stop.IsEnabled=false;
        foreach(var title in new[]{"همه","پوشه‌ها","فایل‌ها","۱۰۰ فایل بزرگ زیردرخت"})filter.Items.Add(title);
        filter.SelectedIndex=0;actions.Children.Add(filter);
        System.Windows.Automation.AutomationProperties.SetName(filter,"فیلتر نوع و اندازه");
        Top(progress);Top(summary);Top(capacity);Top(usedBar);capacity.Visibility=Visibility.Collapsed;
        Top(new ScrollViewer{Content=crumbs,MaxHeight=76,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var legend=new WrapPanel();
        foreach(var pair in new[]{("● پوشه","#55C9DE"),("● فایل","#BAA7FF"),("● ۱۰۰ مگابایت و بیشتر","#FFC369")}){
            var text=Label(pair.Item1);text.Foreground=Tint(pair.Item2);legend.Children.Add(text);
        }
        Top(legend);
        workspace.ColumnDefinitions.Add(new());workspace.ColumnDefinitions.Add(new());
        workspace.RowDefinitions.Add(new());workspace.RowDefinitions.Add(new());
        chart.Child=rings;workspace.Children.Add(chart);
        table.IsReadOnly=true;table.AutoGenerateColumns=false;table.CanUserAddRows=false;table.CanUserSortColumns=true;table.EnableRowVirtualization=true;table.EnableColumnVirtualization=true;
        table.Foreground=CenterChrome.Text;table.Background=table.RowBackground=CenterChrome.Surface;
        table.AlternatingRowBackground=CenterChrome.Alt;table.BorderBrush=table.HorizontalGridLinesBrush=CenterChrome.Rim;
        table.GridLinesVisibility=DataGridGridLinesVisibility.Horizontal;table.ColumnHeaderStyle=CenterChrome.ColumnHeader();
        table.RowHeight=34;table.HeadersVisibility=DataGridHeadersVisibility.Column;
        foreach(var col in new[]{("نام","Name","Name",155),("حجم","Size","Bytes",100),("نوع","Kind","Kind",70),("مسیر","FullPath","FullPath",280)}){
            var style=new Style(typeof(TextBlock));
            style.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center));
            style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
            style.Setters.Add(new Setter(TextBlock.MarginProperty,new Thickness(5,0,5,0)));
            style.Setters.Add(new Setter(TextBlock.ToolTipProperty,new Binding("FullPath")));
            if(col.Item2 is "Size" or "FullPath")style.Setters.Add(new Setter(FlowDirectionProperty,FlowDirection.LeftToRight));
            table.Columns.Add(new DataGridTextColumn{Header=col.Item1,Binding=new Binding(col.Item2),SortMemberPath=col.Item3,Width=col.Item2=="FullPath"?new DataGridLength(1,DataGridLengthUnitType.Star):new DataGridLength(col.Item4),MinWidth=col.Item2=="FullPath"?120:55,ElementStyle=style});
        }
        table.MouseDoubleClick+=(_,e)=>{if(e.OriginalSource is DependencyObject obj && ItemsControl.ContainerFromElement(table,obj) is DataGridRow {Item:DiskNode n})Visit(n);};
        table.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter && table.SelectedItem is DiskNode n){Visit(n);e.Handled=true;}};
        workspace.Children.Add(table);
        void Resize(){
            bool narrow=ActualWidth<780;
            workspace.ColumnDefinitions[0].Width=narrow?new GridLength(0):new GridLength(0.85,GridUnitType.Star);
            workspace.RowDefinitions[0].Height=narrow?new GridLength(215):new GridLength(0);
            Grid.SetRow(chart,narrow?0:1);Grid.SetColumn(chart,narrow?1:0);
            Grid.SetRow(table,1);Grid.SetColumn(table,1);
            workspace.Height=Math.Max(narrow?455:280,ActualHeight-300);
        }
        shell.Children.Add(new ScrollViewer{Content=workspace,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        SizeChanged+=(_,_)=>Resize();Resize();
        choose.Click+=async(_,_)=>{
            var picker=new Microsoft.Win32.OpenFolderDialog();
            if(picker.ShowDialog(this)==true)await ReadFolder(picker.FolderName);
        };
        stop.Click+=(_,_)=>active?.Cancel();
        back.Click+=(_,_)=>{if(current?.Parent is DiskNode up)Visit(up);};
        filter.SelectionChanged+=(_,_)=>Populate();
        Closed+=(_,_)=>{closed=true;active?.Cancel();};
        Draw();
    }

    internal async Task ReadFolder(string path)
    {
        if(active!=null)return;
        using var cts=new CancellationTokenSource();
        active=cts;choose.IsEnabled=back.IsEnabled=filter.IsEnabled=workspace.IsEnabled=crumbs.IsEnabled=false;
        stop.IsEnabled=true;progress.Visibility=Visibility.Visible;
        summary.Text="در حال بررسی اندازهٔ فایل‌ها…";
        var report=new Progress<int>(count=>{if(active==cts&&!closed)summary.Text=$"بررسی {count:N0} ورودی از سقف ۵۰٬۰۰۰";});
        try{
            var data=await Task.Run(()=>StorageScan.Read(path,cts.Token,report));
            cts.Token.ThrowIfCancellationRequested();
            if(closed)return;
            snapshot=data;SetCapacity(data.Root.FullPath);capacity.Visibility=string.IsNullOrEmpty(capacity.Text)?Visibility.Collapsed:Visibility.Visible;Visit(data.Root);
        }catch(OperationCanceledException){summary.Text="بررسی لغو شد.";}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException){summary.Text="خواندن این مسیر ممکن نشد.";}
        finally{
            active=null;
            if(!closed){stop.IsEnabled=false;choose.IsEnabled=filter.IsEnabled=workspace.IsEnabled=crumbs.IsEnabled=true;
                back.IsEnabled=current?.Parent!=null;progress.Visibility=Visibility.Collapsed;}
        }
    }

    void Visit(DiskNode n)
    {
        if(!n.Folder){table.SelectedItem=n;table.ScrollIntoView(n);return;}
        current=n;back.IsEnabled=n.Parent!=null;
        crumbs.Children.Clear();
        var path=new Stack<DiskNode>();
        for(var node=n;node!=null;node=node.Parent)path.Push(node);
        foreach(var part in path){
            var b=new Button{Content=part.Name,ToolTip=part.FullPath,MinHeight=34,MaxWidth=220,Padding=new Thickness(8,4,8,4),Margin=new Thickness(2)};
            b.Click+=(_,_)=>Visit(part);crumbs.Children.Add(b);
        }
        Populate();Draw();
    }
    void Populate()
    {
        if(current==null || snapshot==null)return;
        IEnumerable<DiskNode> nodes=filter.SelectedIndex switch{
            1=>current.Children.Where(n=>n.Folder),2=>current.Children.Where(n=>!n.Folder),
            3=>StorageScan.Files(current).OrderByDescending(n=>n.Bytes).Take(100),_=>current.Children};
        var list=nodes.OrderByDescending(n=>n.Bytes).ToArray();
        table.ItemsSource=list;
        foreach(var col in table.Columns)col.SortDirection=null;
        table.Columns[1].SortDirection=System.ComponentModel.ListSortDirection.Descending;
        summary.Text=$"{current.Size}  •  {list.Length:N0} ردیف  •  {snapshot.Files:N0} فایل در اسکن  •  {snapshot.Skipped} ردشده"+
            (snapshot.Limited?"  •  نتیجهٔ ناقص، سقف زمان یا تعداد":"");
    }

    static Point At(double a,double r)=>new(150+r*Math.Sin(a),150-r*Math.Cos(a));
    internal void Exercise(string output)
    {
        var dir=Directory.CreateTempSubdirectory("hsuite-disk-");
        var paths=new List<string>();
        try{
            for(int i=0;i<15;i++){
                string sub=i%3==0?dir.FullName:System.IO.Path.Combine(dir.FullName,"Group"+i%4,"Sub"+i%2);
                Directory.CreateDirectory(sub);
                string file=System.IO.Path.Combine(sub,i+".bin");
                using(var f=File.Create(file))f.SetLength((i+1)*1024);
                paths.Add(file);
            }
            var data=StorageScan.Read(dir.FullName,default);
            if(data.Root.Bytes!=120*1024 || data.Files!=15 || !StorageScan.Read(dir.FullName,default,null,2).Limited)
                throw new Exception("disk totals");
            try{StorageScan.Read(dir.FullName,new CancellationToken(true));throw new Exception("cancellation");}
            catch(OperationCanceledException){}
            snapshot=data;Visit(data.Root);
            var arc=rings.Children.OfType<Arc>().First(s=>s.Tag is DiskNode{Folder:true});
            arc.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
            if(current?.Parent!=data.Root)throw new Exception("arc");
            back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(current!=data.Root)throw new Exception("back");
            filter.SelectedIndex=3;
            if(table.Items.Count!=15 || ((DiskNode)table.Items[0]).Bytes!=15*1024)throw new Exception("largest");
            filter.SelectedIndex=1;
            if(table.Items.Count!=4)throw new Exception("folders");
            filter.SelectedIndex=2;
            if(table.Items.Count!=5)throw new Exception("files");
            filter.SelectedIndex=0;
        }finally{
            foreach(var file in paths)File.Delete(file);
            foreach(var sub in dir.GetDirectories()){
                foreach(var child in sub.GetDirectories())child.Delete();
                sub.Delete();
            }
            dir.Delete();
        }
    }

    void Draw()
    {
        rings.Children.Clear();
        for(int i=0;i<3;i++){
            double d=132+60*i;
            var halo=new System.Windows.Shapes.Ellipse{Width=d,Height=d,Stroke=CenterChrome.Rim,StrokeThickness=26,Opacity=.22};
            Canvas.SetLeft(halo,150-d/2);Canvas.SetTop(halo,150-d/2);rings.Children.Add(halo);
        }
        var center=Label(current==null?"فضای دیسک":current.Bytes==0?"بدون داده":current.Size);
        center.Width=96;center.TextAlignment=TextAlignment.Center;center.FontWeight=FontWeights.SemiBold;
        center.FlowDirection=FlowDirection.LeftToRight;center.Margin=new Thickness(0);Canvas.SetTop(center,139);Canvas.SetLeft(center,102);
        rings.Children.Add(center);
        if(current==null || current.Bytes==0)return;
        void Layer(DiskNode parent,double start,int level,int branch)
        {
            int childIndex=0;
            foreach(var node in parent.Children.OrderByDescending(x=>x.Bytes)){
                double share=(double)node.Bytes/current.Bytes,angle=share*2*Math.PI;
                if(angle<.012)break;
                double end=start+angle-.008,r=66+level*30;
                var line=new StreamGeometry();
                using(var c=line.Open()){
                    c.BeginFigure(At(start,r),false,false);
                    c.ArcTo(At(end,r),new Size(r,r),0,end-start>Math.PI,SweepDirection.Clockwise,true,false);
                }
                line.Freeze();
                int colorBranch=level==0?childIndex++:branch;
                var segment=new Arc{Data=line,Stroke=Tone(node,colorBranch),StrokeThickness=26,Opacity=1-level*.12,Cursor=Cursors.Hand,
                    ToolTip=$"{node.Name} · {node.Size} · {share:P1}",Tag=node};
                segment.MouseEnter+=(_,_)=>segment.StrokeThickness=29;
                segment.MouseLeave+=(_,_)=>segment.StrokeThickness=26;
                segment.MouseLeftButtonUp+=(_,e)=>{
                    if(!node.Folder){filter.SelectedIndex=0;Visit(node.Parent!);}
                    Visit(node);e.Handled=true;
                };
                rings.Children.Add(segment);
                if(level<2 && node.Folder)Layer(node,start,level+1,colorBranch);
                start+=angle;
            }
        }
        Layer(current,0,0,0);
    }
}
