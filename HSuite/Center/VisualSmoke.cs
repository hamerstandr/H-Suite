using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace H.Center;

internal static class VisualSmoke
{
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T:DependencyObject
    {
        if(root is T item)yield return item;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var child in Descendants<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
    }
    internal static void Run(Window home,string output)
    {
        Directory.CreateDirectory(output);
        var lines=new List<string>();
        void Test(Window w,string name,double width,double height)
        {
            w.ShowInTaskbar=false;w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=-10000;w.Top=-10000;w.Opacity=0;w.Width=width;w.Height=height;
            w.Show();w.UpdateLayout();
            w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));w.UpdateLayout();
            if(w.Icon==null || w.ActualWidth<width-10 || w.ActualHeight<height-10)
                throw new InvalidOperationException(name+" window/icon");
            var buttons=Descendants<Button>(w).Where(b=>b.Content is Grid).ToArray();
            if(buttons.Length<2 || buttons.Any(b=>string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(b))))
                throw new InvalidOperationException(name+" icon captions");
            if(name.StartsWith("home") && buttons.Length<20)
                throw new InvalidOperationException(name+" home actions: "+buttons.Length);
            var view=(FrameworkElement)w.Content;
            var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(view);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(new TransformedBitmap(bitmap,new ScaleTransform(-1,1))));
            using(var f=File.Create(Path.Combine(output,name+".png")))png.Save(f);
            lines.Add($"PASS {name} {w.ActualWidth}x{w.ActualHeight}: {buttons.Length} labeled icon actions");
            w.Hide();
        }
        try{
            Test(home,"home-narrow",420,540);
            Test(home,"home-wide",780,730);
            home.Close();
            var wizard=new ConnectionWizard(output,_=>throw new InvalidOperationException("Unexpected launch"));
            Test(wizard,"wizard",430,510);wizard.Close();
            var link=new LinkWindow("remote");
            Test(link,"remote",430,540);link.Close();
            var storage=new Storage();
            Test(storage,"storage",450,400);storage.Close();
            File.WriteAllLines(Path.Combine(output,"layout-report.txt"),lines);
        }catch(Exception e){File.WriteAllText(Path.Combine(output,"layout-error.txt"),e.ToString());throw;}
    }
}
