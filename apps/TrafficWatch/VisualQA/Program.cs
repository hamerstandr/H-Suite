using System.Linq;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TrafficWatch.View.Dashboard;
using TrafficWatch.Models.Dashboard;
static class Program
{
 [STAThread] static void Main(string[] args)
 {
  if(args.Length!=1) throw new ArgumentException("Expected new output directory");
  Directory.CreateDirectory(args[0]);
  var app=new Application();
  foreach(var name in new[]{"SystemThemeColors","SuiteVisual"})
    app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/TrafficWatch;component/Control/"+name+".xaml")});
  app.Resources["WindowForeground"]=Brushes.White;
  app.Resources["WindowBackground"]=new SolidColorBrush(Color.FromRgb(20,34,55));
  var info=new AddonInfo{Name="QA",Description="Synthetic only"};
  foreach (var compact in new[]{true,false})
   foreach (var graph in new[]{false,true})
    foreach(var width in new[]{264,292})
    {
      var window=(TrafficWatch.PopWindow)Activator.CreateInstance(typeof(TrafficWatch.PopWindow),
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance,null,new object[]{compact,graph},null)!;
      if(window.Icon is null || double.IsNaN(window.Height)) throw new Exception("Invalid floating monitor chrome");
      var content=(FrameworkElement)window.Content;
      window.Width=width;
      var size=new Size(width,window.Height);
      content.Measure(size);content.Arrange(new Rect(size));content.UpdateLayout();
      if(content.ActualWidth!=width || Math.Abs(content.ActualHeight-size.Height)>1) throw new Exception("Invalid monitor bounds");
      var panel=(FrameworkElement)window.FindName(compact?"M2":"M1");
      var chart=(FrameworkElement)window.FindName("M3");
      if(panel.Visibility!=Visibility.Visible || chart.Visibility!=(graph?Visibility.Visible:Visibility.Collapsed)) throw new Exception("Incorrect layout state");
      if(panel.ActualWidth<240 || panel.ActualHeight<50) throw new Exception("Monitor content clipped");
      var valueLabels = compact
        ? panel.FindVisualChildren<Label>().ToArray()
        : new[]{(Label)window.FindName("lblDownload"),(Label)window.FindName("lblUpload"),(Label)window.FindName("lblBytesSent"),(Label)window.FindName("lblBytesReceived")};
      if(valueLabels.Length<2 || valueLabels.Any(l=>l.Foreground is not SolidColorBrush brush ||
          (!SystemParameters.HighContrast && (brush.Color.R<160 || brush.Color.G<160 || brush.Color.B<160)) || l.ActualHeight<10))
          throw new Exception("Traffic values have insufficient contrast or height: "+string.Join(";",valueLabels.Select(l=>$"{l.Foreground}|{l.ActualHeight}|{l.Content != null}")));
      if(!compact)
      {
       var combo=(ComboBox)window.FindName("cmbInterface");
       var settings=(Button)window.FindName("ButtenView");
       if(combo.ActualWidth<130 || settings.ActualHeight<32 || !settings.Focusable) throw new Exception("Settings or adapter controls inaccessible");
      }
      var bmp=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
      bmp.Render(content);
      var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
      string name=$"floating-{(compact?"compact":"expanded")}-{(graph?"chart":"plain")}-{width}";
      using var file=File.Create(Path.Combine(args[0],name+".png"));encoder.Save(file);
      Console.WriteLine("PASS "+name+" "+window.Height);
    }
  var tokenEntry=new TrafficWatch.PrivateTokenEntry { Text="synthetic-token-not-real" };
  var masked=(PasswordBox)tokenEntry.Children[0];
  var plain=(TextBox)tokenEntry.Children[1];
  var toggle=(Button)tokenEntry.Children[2];
  if(masked.Visibility!=Visibility.Visible || plain.Visibility!=Visibility.Collapsed || plain.Text!="") throw new Exception("Token not masked by default");
  toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(plain.Text!="synthetic-token-not-real" || plain.Visibility!=Visibility.Visible) throw new Exception("Explicit token reveal failed");
  plain.Text="synthetic-edited";
  toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(plain.Text!="" || plain.Visibility!=Visibility.Collapsed || tokenEntry.Text!="synthetic-edited") throw new Exception("Token did not remask or preserve edits");
  Console.WriteLine("PASS token masking and explicit reveal/remask (synthetic only)");
  var monitor=new TrafficWatch.View.Monitor.MonitorProcess(-1);
  monitor.NewData(new System.Collections.Generic.List<TrafficWatch.Services.Detail.UDOneItem>{new(-1,512,1024)},1);
  if(monitor.Icon is null) throw new Exception("Missing taskbar icon");
  var monitorContent=(FrameworkElement)monitor.Content;
  monitor.Content=null;
  foreach(var size in new[]{new Size(420,360),new Size(640,480)})
   foreach(var target in new[]{("dashboard",(FrameworkElement)new DashboardView()),("system",new SystemMonitorTab(info,true)),("download",new DownloadManagerTab(info,true)),("music",new MusicPlayerTab(info)),("generic",new GenericAddonTab(info)),("monitor",monitorContent)})
   {
    var border=new Border{Background=(Brush)app.Resources["WindowBackground"],Child=target.Item2};
    border.Measure(size); border.Arrange(new Rect(size)); border.UpdateLayout();
    if(target.Item2.ActualWidth<300 || target.Item2.ActualHeight<250) throw new Exception("Insufficient surface: "+target.Item1);
    var bmp=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
    bmp.Render(border);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
    using var file=File.Create(Path.Combine(args[0],target.Item1+"-"+size.Width+".png"));encoder.Save(file);
    if(target.Item1=="monitor")
    {
     var chart=(TrafficWatch.Control.ChartTraffic)monitor.FindName("Chart1");
     var canvas=(Canvas)chart.FindName("PART_ChartCanvas");
     if(canvas.Children.Count!=2) throw new Exception("Expected two traffic lines");
     var receive=(System.Windows.Shapes.Path)canvas.Children[0];
     var send=(System.Windows.Shapes.Path)canvas.Children[1];
     if(send.StrokeDashArray.Count==0 || receive.StrokeDashArray.Count!=0) throw new Exception("Traffic line patterns differ incorrectly");
     if(!SystemParameters.HighContrast &&
       (((SolidColorBrush)receive.Stroke).Color!=Color.FromRgb(108,235,221) ||
        ((SolidColorBrush)send.Stroke).Color!=Color.FromRgb(255,158,158))) throw new Exception("Traffic palette mapping incorrect");
    }
    Console.WriteLine("PASS "+target.Item1+" "+size);
    border.Child=null;
   }
 }
 static System.Collections.Generic.IEnumerable<T> FindVisualChildren<T>(this DependencyObject root) where T:DependencyObject
 {
   for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
   {
     var child=VisualTreeHelper.GetChild(root,i);
     if(child is T found) yield return found;
     foreach(var item in child.FindVisualChildren<T>()) yield return item;
   }
 }
}
