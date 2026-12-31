using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
namespace ToDoHWork2
{
    public partial class App : Application
    {
        private H.Core.SingleInstance? instance;
        protected override void OnStartup(StartupEventArgs e)
        {
            H.UI.Glass.Install(true);
            base.OnStartup(e);
            if(e.Args.Length==2 && e.Args[0]=="--test-layout")
            {
                TestLayout(e.Args[1]);
                return;
            }
            instance=H.Core.SingleInstance.TryEnter("tasks",out var registration);
            if(instance==null){if(registration==H.Core.SingleInstance.Registration.Unavailable)H.UI.WindowActivation.ReportUnavailable();Shutdown();return;}
            Services.Dashboard.DashboardAddonService.Instance.Initialize();
            MainWindow = new MainWindow();
            instance.Listen(()=>Dispatcher.BeginInvoke(new Action(()=>H.UI.WindowActivation.Show(MainWindow))));
            MainWindow.Show();
        }
        protected override void OnExit(ExitEventArgs e)
        {
            instance?.Dispose();base.OnExit(e);
        }
        private void TestLayout(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                using var report=new StreamWriter(Path.Combine(path,"report.txt"));
                var book=new WorkBook();
                var t=book.Add("کارهای آزمایشی");
                t.Add("عنوان کوتاه");
                t.Add("عنوان بلند برای آزمودن خوانایی و نمایش کامل چند خط در پنجره کوچک");
                t.Items[0].Complte=true;
                var w=new MainWindow(book);
                MainWindow=w;
                w.ShowInTaskbar=false; w.Opacity=0; w.WindowStartupLocation=WindowStartupLocation.Manual; w.Left=-10000; w.Top=-10000; w.Show();
                foreach(var size in new[]{new Size(420,480),new Size(620,520),new Size(760,560),new Size(1200,750)})
                {
                    w.Width=size.Width; w.Height=size.Height; w.UpdateLayout();
                    w.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));w.UpdateLayout();
                    if(w.HeaderSubtitle.IsVisible!=(size.Width>=560)||w.HeaderTitle.ActualWidth<45||w.HeaderActions.ActualWidth<100)throw new InvalidOperationException("Responsive header "+size);
                    report.WriteLine($"MEASURE {size}: title {w.HeaderTitle.ActualWidth:0}, actions {w.HeaderActions.ActualWidth:0}");report.Flush();
                    if(w.WorkList.SelectedItem is not TabItem {Content: Page p} || p.List1.ActualHeight<70 || p.Text1.ActualWidth<80 || w.Icon==null || w.TaskbarItemInfo.ThumbButtonInfos.Count!=1 || Math.Abs(w.TaskbarItemInfo.ProgressValue-.5)>.01) throw new InvalidOperationException("Layout or taskbar " + size + "; window " + w.ActualWidth + "x" + w.ActualHeight + "; taskbar " + w.TaskbarItemInfo.ProgressValue + "; selected " + (w.WorkList.SelectedItem is TabItem { Content: Page pageFixture } ? pageFixture.List1.ActualHeight + "/" + pageFixture.Text1.ActualWidth : "none"));
                    var root=w.LayoutRoot;
                    var png=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
                    png.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(png));using(var f=File.Create(Path.Combine(path,$"layout-{size.Width}.png")))enc.Save(f);
                    report.WriteLine($"PASS {size}: list {p.List1.ActualWidth:0}x{p.List1.ActualHeight:0}; input {p.Text1.ActualWidth:0}; taskbar 50%");
                }
                var page=(Page)((TabItem)w.WorkList.SelectedItem).Content;
                page.Text1.Text="کار سوم";page.AddBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(t.Items.Count!=3 || Math.Abs(w.TaskbarItemInfo.ProgressValue-1.0/3)>.01) throw new InvalidOperationException("Add or progress");
                var check=new CheckBox { IsChecked=true };
                t.Items[1].Complte=true; page.RefreshProgress();
                if(Math.Abs(w.TaskbarItemInfo.ProgressValue-2.0/3)>.01) throw new InvalidOperationException("Completion");
                w.AddNewWork("فهرست دوم");
                if(book.Works.Count!=2 || w.TaskbarItemInfo.ProgressState!=TaskbarItemProgressState.None)throw new InvalidOperationException("New list");
                foreach(int index in new[]{0,1,0}){
                    w.WorkList.SelectedIndex=index;w.UpdateLayout();
                    foreach(TabItem tab in w.WorkList.Items){
                        if(tab.Template.FindName("SelectedMarker",tab) is not Border marker || marker.Visibility!=(tab.IsSelected?Visibility.Visible:Visibility.Collapsed) ||
                           tab.Header is not StackPanel labels || labels.Children[0] is not TextBlock title || labels.Children[1] is not TextBlock date ||
                           !Equals((title.Foreground as SolidColorBrush)?.Color,(tab.Foreground as SolidColorBrush)?.Color) || !Equals((date.Foreground as SolidColorBrush)?.Color,(tab.Foreground as SolidColorBrush)?.Color))
                            throw new InvalidOperationException("Shared tab selected/header style");
                    }
                }
                report.WriteLine("PASS native tab selection and title/date foreground inheritance");
                var dialog=new InputDialog("نام برنامه آزمایشی"){Owner=w,Opacity=0};
                dialog.Show();dialog.UpdateLayout();
                if(dialog.Icon==null || dialog.InputTextBox.ActualWidth<100)throw new InvalidOperationException("Dialog");
                dialog.Close();
                report.WriteLine("PASS synthetic add, progress, new list, dialog icon and size; no database or publisher");
                w.Close();Shutdown(0);
            }
            catch(Exception ex){File.WriteAllText(Path.Combine(path,"error.txt"),ex.ToString());Shutdown(1);}
        }
    }
}