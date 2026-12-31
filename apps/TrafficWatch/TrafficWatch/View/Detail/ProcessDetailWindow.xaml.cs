using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using TrafficWatch.Services.Detail;

namespace TrafficWatch.View.Detail
{
    /// <summary>
    /// Interaction logic for ProcessDetailWindow.xaml
    /// </summary>
    public partial class ProcessDetailWindow : Window
    {
        public ProcessDetailWindow(int id) : this(new ProcessView(id))
        {

        }

        internal ProcessDetailWindow(bool layoutOnly)
        {
            InitializeComponent();
            H.UI.Glass.Attach(this,TrafficWatch.Services.TrafficPalette.Dark);
        }
        public ProcessDetailWindow(ProcessView tempP)
        {
            this.Process = tempP;
            InitializeComponent();
            H.UI.Glass.Attach(this,TrafficWatch.Services.TrafficPalette.Dark);
            ProcessID.Text = Process.ID + "";
            if (Process.SuccessGetInfo)
            {
                ProcessName.Text = Process.Name ?? Tool.GetStringResource("Unknown");
                ProcessIcon.Source = Process.Image;
                if (Process.FilePath == null && !Tool.IsAdministrator())
                {
                    OpenButtonImage.Source = Imaging.CreateBitmapSourceFromHIcon(SystemIcons.Shield.Handle,
                        Int32Rect.Empty, BitmapSizeOptions.FromRotation(Rotation.Rotate0));
                    OpenButtonText.Text = Tool.GetStringResource("RunAsAdministratorToGetMoreInformation");
                    OpenButton.Click += OpenButton_RunAsAdmin_Click;
                }
                else
                {
                    if (Process.FilePath == null)
                    {
                        OpenButton.IsEnabled = false;
                    }
                    else
                    {
                        ProcessPath.Text = Process.FilePath;
                        OpenButton.Click += OpenButton_OpenPath_Click;
                    }
                }
            }
            else
            {
                ContentGrid.IsEnabled = false;
            }
        }

        private void OpenButton_OpenPath_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + Process.FilePath + "\"");
        }

        private async void OpenButton_RunAsAdmin_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current is not App app)return;
            var exe=Environment.ProcessPath;
            if(exe==null || !string.Equals(System.IO.Path.GetFileName(exe),"TrafficWatch.exe",StringComparison.OrdinalIgnoreCase)){
                MessageBox.Show(this,"ابتدا نسخهٔ نصبی پایش ترافیک را باز کنید.","پایش ترافیک");return;
            }
            TrafficRestart.Result result;
            OpenButton.IsEnabled=false;
            try
            {
                using var handshake=new TrafficRestartHandshake();
                result=await TrafficRestart.RequestAsync(()=>{
                    var info=new ProcessStartInfo(exe){UseShellExecute=true,Verb="runas",WorkingDirectory=System.IO.Path.GetDirectoryName(exe)!};
                    info.ArgumentList.Add("--restart-after-exit");
                    info.ArgumentList.Add(handshake.Nonce);
                    info.ArgumentList.Add("-processid");
                    info.ArgumentList.Add(Process.ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    using var process=System.Diagnostics.Process.Start(info);
                    return process!=null;
                },async ()=>{
                    if(!await Task.Run(handshake.WaitReady))return false;
                    handshake.Commit();return true;
                },app.TryToExit);
            }
            catch(Exception ex) when(ex is UnauthorizedAccessException or InvalidOperationException or System.IO.IOException){result=TrafficRestart.Result.Failed;}
            finally{OpenButton.IsEnabled=true;}
            if(result==TrafficRestart.Result.Failed)
                MessageBox.Show(this,"اجرای مجدد ممکن نشد؛ نسخهٔ فعلی همچنان باز است.","پایش ترافیک");
        }

        private ProcessView process;

        public ProcessView Process { get => process; set => process = value; }

        private void Window_SourceInitialized(object sender, EventArgs e)
        {
            if (!Process.SuccessGetInfo)
            {
                Dispatcher.InvokeAsync(new Action(() =>
                {
                    MessageBox.Show(Tool.GetStringResource("CantGetInformationOfThisProcessMaybeItsNotRunningNow_"),
                        Tool.GetStringResource("ERROR"));
                }));
            }
        }

        private void OpenButton_Click(object sender, RoutedEventArgs e)
        {

            Monitor.MonitorProcess w = new Monitor.MonitorProcess(Process.ID);
            w.Show();
        }
    }
}
