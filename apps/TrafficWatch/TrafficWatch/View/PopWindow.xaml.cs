
using TrafficWatch.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using TrafficWatch.Control;
using TrafficWatch.Extensions;
using TrafficWatch.Properties;
using TrafficWatch.Services.Detail;
using TrafficWatch.View;
using WindowsDesktop;

namespace TrafficWatch
{
    /// <summary>
    /// Interaction logic for PopWindow.xaml
    /// </summary>
    public partial class PopWindow : Window, ICanMoveDetailWindowToRightPlace
    {

        #region Network
        private sealed record AdapterInfo(string Name, string Type, string Address);
        private readonly List<AdapterInfo> goodAdapters = new();
        private int pendingAdapterSnapshot;
        // Adapter metadata is secondary to captured traffic. Never block the dispatcher
        // or reset valid capture measurements when Windows network queries are unavailable.
        private async void InitializeNetworkInterface()
        {
            if (System.Threading.Interlocked.Exchange(ref pendingAdapterSnapshot, 1) != 0) return;
            try
            {
                var snapshot = await System.Threading.Tasks.Task.Run(() =>
                {
                    var adapters = new List<AdapterInfo>();
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        try
                        {
                            if (nic.OperationalStatus != OperationalStatus.Up ||
                                nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                            string address = "—";
                            foreach (var info in nic.GetIPProperties().UnicastAddresses)
                            {
                                if (info.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                { address = info.Address.ToString(); break; }
                            }
                            adapters.Add(new AdapterInfo(nic.Name, nic.NetworkInterfaceType.ToString(), address));
                        }
                        catch (Exception ex) { Trace.TraceWarning("TrafficWatch adapter metadata: {0}", ex.GetType().Name); }
                    }
                    return adapters;
                });
                if (Dispatcher.HasShutdownStarted) return;
                var selection = cmbInterface.SelectedItem as string;
                goodAdapters.Clear();
                goodAdapters.AddRange(snapshot);
                cmbInterface.Items.Clear();
                foreach (var adapter in goodAdapters) cmbInterface.Items.Add(adapter.Name);
                cmbInterface.SelectedIndex = selection != null && cmbInterface.Items.Contains(selection)
                    ? cmbInterface.Items.IndexOf(selection) : (goodAdapters.Count > 0 ? 0 : -1);
            }
            catch (Exception ex) { Trace.TraceWarning("TrafficWatch adapter snapshot: {0}", ex.GetType().Name); }
            finally { System.Threading.Interlocked.Exchange(ref pendingAdapterSnapshot, 0); }
        }
        int refresh = 11;
        private readonly System.Threading.CancellationTokenSource connectionStop = new();
        private bool connectionStarted;
        private readonly System.Threading.SemaphoreSlim connectionChanged = new(0, 1);
        private void ConnectionAddressChanged(object? sender, EventArgs e)
        {
            try { connectionChanged.Release(); }
            catch (System.Threading.SemaphoreFullException) { }
        }
        private void StopConnectionMonitor()
        {
            NetworkChange.NetworkAddressChanged -= ConnectionAddressChanged;
            connectionStop.Cancel();
        }
        internal void RenderConnection(ConnectivityLevel level)
        {
            var language = TrafficWatch.Resources.Languages.LanguageService.CurrentLanguageCode;
            foreach (var label in new[] { ConnectionStatusText, CompactConnectionText })
            {
                label.Text = ConnectivityMonitor.Label(level, language);
                label.ToolTip = ConnectivityMonitor.Explanation(language);
                label.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, ConnectivityMonitor.ColorKey(level));
            }
        }
        private async void StartConnectionMonitor(object sender, RoutedEventArgs e)
        {
            if (connectionStarted) return;
            connectionStarted = true;
            NetworkChange.NetworkAddressChanged += ConnectionAddressChanged;
            RenderConnection(ConnectivityLevel.Checking);
            var token = connectionStop.Token;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var state = await System.Threading.Tasks.Task.Run(() => ConnectivityMonitor.CheckAsync(token), token);
                        if (token.IsCancellationRequested || Dispatcher.HasShutdownStarted) return;
                        RenderConnection(state);
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        Trace.TraceWarning("TrafficWatch connectivity: {0}", ex.GetType().Name);
                        if (!Dispatcher.HasShutdownStarted) RenderConnection(ConnectivityLevel.Checking);
                    }
                    // Coalesce interface notifications and avoid bursts; a lost or restored
                    // address triggers a prompt recheck rather than waiting the whole period.
                    if (await connectionChanged.WaitAsync(TimeSpan.FromSeconds(30), token))
                        await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(2), token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        }

        #endregion
        
        private readonly Control.TrayIcon _trayIcon;
        public static PopWindow Me;
        public PopWindow() : this(false) { }
        internal PopWindow(bool layoutOnly)
        {
            (Application.Current as App)?.StartupPhase("main-view-xaml");
            InitializeComponent();
            if(layoutOnly)return;
            Me = this;
            Loaded += StartConnectionMonitor;
            Closed += (_, _) => StopConnectionMonitor();
            (Application.Current as App)?.StartupPhase("main-view-tray");
            _trayIcon = Control.TrayIcon.GetInstance();
            _trayIcon.Invoked += TrayIcon_Invoked;


            //G1.Background = null;



            // Move keyboard focus to the first element. Disabled this since it is ugly but not sure invisible
            // visuals are preferrable.
            // Activated += (s,e) => MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

            SourceInitialized += (s, e) => UpdateTheme();
            InitializeTimer();
            R2.Height = new GridLength(1, GridUnitType.Auto);
            R1.Height = new GridLength(0);
            R0.Height = new GridLength(0);



            (Application.Current as App)?.StartupPhase("main-view-settings");
            var t = Program.ReadSetting("TopWindows", "0");
            if (t == "1") this.Topmost = true; else this.Topmost = false;
            var c = Program.ReadSetting("Chart", "0");
            if (c == "1") Chart(true); else Chart(false);
            var m = Program.ReadSetting("Max", "1");
            if (m == "1") Max(true); else Max(false);
            var h = Program.ReadSetting("Hiden", "0");
            if (h == "1") CreateAndHideWindow(); else CreateAndShowWindow();
            double temp = MaxDownload;
            _=double.TryParse(Program.ReadSetting("MaxDownload", "0"), out temp);
            MaxDownload = temp;
            SetMaxDownload(MaxDownload);
            //
            (Application.Current as App)?.StartupPhase("main-view-detail");
            detailWindow = new DetailWindow(this);
            detailWindow.IsVisibleChanged += DetailWindow_IsVisibleChanged;
            (Application.Current as App)?.StartupPhase("main-view-desktop");
            try { App.Pin(this); }
            catch (Exception ex) { (Application.Current as App)?.StartupWarning("desktop-pin", ex); }

        }
        internal void TopWindows()
        {
            if (!this.Topmost)
            { Program.WriteSetting("TopWindows", "1"); this.Topmost = true; }
            else { Program.WriteSetting("TopWindows", "0"); this.Topmost = false; }
        }
        #region Detail + Edge
        readonly System.Windows.Threading.DispatcherTimer TimerHiddenEdge = new System.Windows.Threading.DispatcherTimer();

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr handle = (new WindowInteropHelper(this)).Handle;
            HwndSource.FromHwnd(handle).AddHook(new HwndSourceHook(WindowProc));

            taskBarCreatedMsg = WinAPIWrapper.RegisterWindowMessage("TaskbarCreated");
            uCallBackMsg = WinAPIWrapper.RegisterWindowMessage("APPBARMSG_CSDN_HELPER_USTC.Software.hanyizhao.NetSpeedMonitor");
            RegisterAppBar(true);
        }
        /// <summary>
        /// Initialize the Timer
        /// </summary>
        private void InitializeTimer()
        {
            TimerHiddenEdge.Interval = new TimeSpan(0, 0, 1);
            TimerHiddenEdge.Tick += new EventHandler(Timer_Tick);
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            //Console.WriteLine("DispatcherTimer_Tick: " + DateTime.Now);
            if (CheckHasFullScreenApp(out _))
            {
                //TimerHiddenEdge.IsEnabled = false;
                HideAllView(true);
            }
            //else
            //{
            //    if (TimerHiddenEdge.Interval < maxSpan)
            //    {
            //        TimerHiddenEdge.Interval += spaceTimeSpan;
            //    }
            //}
        }
        private void DetailWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (detailWindow.Visibility == Visibility.Hidden)
            {
                TryToEdgeHide();
            }
        }
        public void NewData(UDStatistic statistics)
        {
            //Detaile windows
            if (detailWindow?.Visibility == Visibility.Visible)
            {
                detailWindow.NewData(statistics.items, statistics.timeSpan);
            }
            //MonitorProcess
            View.Monitor.MonitorProcess.Me?.NewData(statistics.items, statistics.timeSpan);
            if (!isEdgeHide && refresh > 10)
            {
                InitializeNetworkInterface();
                refresh = -1;
            }
            refresh++;
            //update Ui
            UpdateUi(statistics, statistics.timeSpan);
            State = statistics;
            // Peak records stay visible in the monitor without issuing routine notifications.
            if (statistics.download > MaxDownload) SetMaxDownload(statistics.download);
            if (alertLimiter.Observe(statistics.download, statistics.timeSpan, Environment.TickCount64, peakNotifications))
                ShowToster($"اوج دریافت: {Tool.GetNetSpeedString(statistics.download, statistics.timeSpan)}");
            
        }
        public UDStatistic State;
        /// <summary>
        /// Update GUI components for the network interfaces
        /// </summary>
        private void UpdateUi(UDStatistic item, double timeSpan)
        {
            CaptureStatusText.Text = "پایش فعال";
            CaptureStatusText.Foreground = (Brush)FindResource("TrafficAccent");
            lblBytesSent.Content = Tool.ToString(App._History.Data.Total.Upload);
            lblBytesReceived.Content = Tool.ToString(App._History.Data.Total.Download);
            lblUpload.Content = Tool.GetNetSpeedString(item.upload, timeSpan);
            lblDownload.Content = Tool.GetNetSpeedString(item.download, timeSpan);
            _trayIcon.BalloonTipText("↑ " + lblUpload.Content + " ↓ " + lblDownload.Content);
            if (!isEdgeHide)
            {
                Chart1.Downloaded(item.download / 1024);
                Chart1.Uploaded(item.upload / 1024);
            }

            var index = cmbInterface.SelectedIndex;
            var info = index >= 0 && index < goodAdapters.Count ? goodAdapters[index] : null;
            lblInterfaceType.Content = info?.Type ?? "—";
            labelIPAddress.Content = info?.Address ?? "—";
        }
        //int index = 0;
        /// <summary>
        /// set MaxDownload and mathd Mid
        /// </summary>
        /// <param name="SpeedDownload">Download</param>
        private void SetMaxDownload(double SpeedDownload)
        {
            if (MaxDownload != SpeedDownload) Program.WriteSetting("MaxDownload", SpeedDownload.ToString());
            MaxDownload = SpeedDownload;

            
        }

        private readonly TrafficAlertLimiter alertLimiter = new();
        private bool peakNotifications = Program.ReadSetting(TrafficAlertLimiter.SettingKey, "0") == "1";
        internal bool PeakNotifications => peakNotifications;
        internal void TogglePeakNotifications()
        {
            bool enabled = !peakNotifications;
            try { Program.WriteSetting(TrafficAlertLimiter.SettingKey, enabled ? "1" : "0"); }
            catch (Exception ex)
            {
                Trace.TraceWarning("Unable to save peak notification preference: {0}", ex.GetType().Name);
                MessageBox.Show("ذخیرهٔ تنظیم اعلان ممکن نشد. دوباره تلاش کنید.", "پایش ترافیک", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            peakNotifications = enabled;
            if (!enabled) toster?.Close();
        }
        void ShowToster(string Message)
        {
            if (toster == null)
            {
                toster = new Toster(Message);
                toster.Closed += Toster_Closed;
                toster.Show();
            }
            else
                toster.Text.Text = Message;
        }

        private void Toster_Closed(object sender, EventArgs e)
        {
            toster.Closed -= Toster_Closed;
            toster = null;
        }

        Toster toster;

        private double maxDownload = 0;
        public void ResetMaxSpeed()
        {
            SetMaxDownload(0);
        }
        public void ResetHistory()
        {
            SetMaxDownload(0);
            App._History.Data.Total = new DataHistory();
            App._History.Data.Date = DateTime.Now;
            App._History.Data.ListHistory.Clear();
            App._History.Save();
        }
        private int uCallBackMsg, taskBarCreatedMsg=0;
        private TimeSpan minSpan = new TimeSpan(2500000);// 0.2s
        //private TimeSpan maxSpan = new TimeSpan(0, 0, 7);
        //private TimeSpan spaceTimeSpan = new TimeSpan(7500000);
        private readonly DetailWindow detailWindow;

        public bool isEdgeHide = false;
        private readonly double edgeHideSpace = 4;

        private double oldLeft, oldTop;
        private DateTime leftPressTime = DateTime.Now;

        public readonly Thickness windowPadding = new Thickness(-3, 0, -3, -3);
        private void HideAllView(bool hide)
        {
            if (hide)
            {
                Hide();
                detailWindow?.OthersWantHide(true);
            }
            else
            {
                Show();
            }
        }


        public void TryToEdgeShow()
        {
            if (isEdgeHide)
            {
                if (Top + windowPadding.Top < 0)
                {
                    Top = windowPadding.Top;
                }
                if (Top + Height + windowPadding.Bottom > SystemParameters.PrimaryScreenHeight)
                {
                    Top = SystemParameters.PrimaryScreenHeight - Height - windowPadding.Bottom;
                }
                if (Left + windowPadding.Left < 0)
                {
                    Left = windowPadding.Left;
                }
                if (Left + Width + windowPadding.Right > SystemParameters.PrimaryScreenWidth)
                {
                    Left = SystemParameters.PrimaryScreenWidth - Width - windowPadding.Right;
                }
                isEdgeHide = false;
                SaveLeftAndTopToSettings();
            }

        }

        public void TryToEdgeHide()
        {
            if (Application.Current is App app)
            {
                if (!app.screenLengthMaxOne)
                {
                    if (Settings.Default.edgeHide)
                    {
                        if (!isEdgeHide)
                        {
                            if (!detailWindow.IsVisible)
                            {
                                if (Top - windowPadding.Top <= 2)
                                {
                                    Top = -windowPadding.Bottom - Height + edgeHideSpace;
                                    isEdgeHide = true;
                                }
                                else if (SystemParameters.PrimaryScreenHeight - (Top + Height + windowPadding.Bottom) <= 2)
                                {
                                    Top = SystemParameters.PrimaryScreenHeight + windowPadding.Top - edgeHideSpace;
                                    isEdgeHide = true;
                                }
                                else if (Left - windowPadding.Left <= 2)
                                {
                                    Left = -windowPadding.Right - Width + edgeHideSpace;
                                    isEdgeHide = true;
                                }
                                else if (SystemParameters.PrimaryScreenWidth - (Left + Width + windowPadding.Right) <= 2)
                                {
                                    Left = SystemParameters.PrimaryScreenWidth + windowPadding.Left - edgeHideSpace;
                                    isEdgeHide = true;
                                }
                                SaveLeftAndTopToSettings();
                            }
                        }
                    }

                }
            }
        }
        public void TryToSetEdgeHide(bool edgeHide)
        {
            TimerHiddenEdge.IsEnabled = true;
            Settings.Default.edgeHide = edgeHide;
            Settings.Default.Save();
            if (edgeHide)
            {
                TryToEdgeHide();
            }
            else
            {
                TryToEdgeShow();
            }
        }
        private void SaveLeftAndTopToSettings()
        {
            Settings.Default.MainWindowLeft = Left;
            Settings.Default.MainWindowTop = Top;
            Settings.Default.Save();
        }

        private void VolumeWindow_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            //var cm = _trayIcon.BuildContextMenu();
            //cm.Placement = PlacementMode.Mouse;
            //cm.IsOpen = true;
        }

        private void G1_MouseEnter(object sender, MouseEventArgs e)
        {
            //detailWindow.OthersWantShow(false);
            TryToEdgeShow();
            UpdateTheme();
        }


        private void G1_MouseLeave(object sender, MouseEventArgs e)
        {
            detailWindow.OthersWantHide(false);
            TryToEdgeHide();
            UpdateTheme();
        }

        private void G1_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            //detailWindow.OthersWantHide(true);
            leftPressTime = DateTime.Now;
            oldLeft = Left;
            oldTop = Top;
            try { DragMove(); } catch { }
            
            SaveLeftAndTopToSettings();
        }

        public void RegisterAppBar(bool register)
        {
            Services.Detail.APPBARDATA abd = new Services.Detail.APPBARDATA();
            abd.cbSize = Marshal.SizeOf(abd);
            abd.hWnd = new WindowInteropHelper(this).Handle;

            if (register)
            {
                //register
                abd.uCallbackMessage = uCallBackMsg;
                _ = WinAPIWrapper.SHAppBarMessage((int)Services.Detail.ABMsg.ABM_NEW, ref abd);
                // Check whether there is a full screen app now.
                HideAllView(CheckHasFullScreenApp(out _));
            }
            else
            {
                WinAPIWrapper.SHAppBarMessage((int)Services.Detail.ABMsg.ABM_REMOVE, ref abd);
            }
        }
        /// <summary>
        /// Call this method in main thread.
        /// </summary>
        /// <param name="causeNotFillScreen">The foreground window is not a full screen App because it doesn't fill the screen.
        /// Otherwise, because it is Window Explorer or...</param>
        /// <returns></returns>
        private bool CheckHasFullScreenApp(out bool causeNotFillScreen)
        {
            causeNotFillScreen = false;
            bool result;
            IntPtr foreWindow = WinAPIWrapper.GetForegroundWindow();
            WinAPIWrapper.GetWindowThreadProcessId(foreWindow, out uint processid);
            String foreGroundWindowName = "";
            try
            {
                foreGroundWindowName = Process.GetProcessById((int)processid).ProcessName;
                //Console.WriteLine("foreGroundWindowName:" + foreGroundWindowName);
            }
            catch (Exception)
            {
            }
            if (foreGroundWindowName != "explorer" && !foreWindow.Equals(new WindowInteropHelper(this).Handle))//"SearchUI"
            {
                IntPtr deskWindow = WinAPIWrapper.GetDesktopWindow();
                if (!foreWindow.Equals(deskWindow) && !foreWindow.Equals(WinAPIWrapper.GetShellWindow()))
                {
                    WinAPIWrapper.GetWindowRect(foreWindow, out Services.Detail.RECT foreWindowRECT);
                    WinAPIWrapper.GetWindowRect(deskWindow, out Services.Detail.RECT deskWindowRECT);
                    //Console.WriteLine("foreWindow RECT:" + foreWindowRECT);
                    //Console.WriteLine("deskWindow RECT:" + deskWindowRECT);
                    // Check whether foreground Window fills main screen.
                    result = foreWindowRECT.left <= deskWindowRECT.left
                        && foreWindowRECT.top <= deskWindowRECT.top
                        && foreWindowRECT.right >= deskWindowRECT.right
                        && foreWindowRECT.bottom >= deskWindowRECT.bottom;
                    causeNotFillScreen = true;
                }
                else
                {
                    // Foreground Window is DeskWindow or ShellWindow.
                    result = false;
                }
            }
            else
            {
                // Foreground window is Windows Explorer or MainWindow itself.
                result = false;
            }
            if (result)
            {

            }
            return result;
        }
        private IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == taskBarCreatedMsg)
            {
                Console.WriteLine("Receive Message: TaskbarCreated");
                TimerHiddenEdge.IsEnabled = false;
                RegisterAppBar(false);
                RegisterAppBar(true);
            }
            if (msg == uCallBackMsg)
            {
                if (wParam.ToInt32() == (int)ABNotify.ABN_FULLSCREENAPP)
                {
                    bool hasFull = false;
                    if (lParam.ToInt32() == 1)
                    {
                        hasFull = CheckHasFullScreenApp(out bool notSure);
                        if (!hasFull && notSure)
                        {
                            // Now taskbar tells us where is a full screen app. But it doesn't not fill screen now. Maybe it will fill screen later.
                            if (!TimerHiddenEdge.IsEnabled)
                            {
                                TimerHiddenEdge.Interval = minSpan;
                                TimerHiddenEdge.IsEnabled = true;
                            }
                        }
                        else
                        {
                            TimerHiddenEdge.IsEnabled = false;
                        }
                    }
                    else
                    {
                        TimerHiddenEdge.IsEnabled = false;
                    }
                    HideAllView(hasFull);
                }
            }
            return IntPtr.Zero;
        }

        public readonly Thickness windowMargin = new Thickness(-3, 3, -3, 0);

        public double MaxDownload { get => maxDownload; set => maxDownload = value; }

        void ICanMoveDetailWindowToRightPlace.MoveDetailWindowToRightPlace(DetailWindow dw)
        {
            Thickness pa = windowMargin;
            Rect mainRect = new Rect(Left - pa.Left, Top - pa.Top,
                Width + pa.Left + pa.Right, Height + pa.Top + pa.Bottom);
            Rect workArea = SystemParameters.WorkArea;
            if (workArea.Bottom - mainRect.Bottom >= dw.Height)//bellow
            {
                dw.Top = mainRect.Bottom;
                if (mainRect.Left + dw.Width <= workArea.Right)
                {
                    dw.Left = mainRect.Left;
                }
                else
                {
                    dw.Left = mainRect.Right - dw.Width;
                }

            }
            else if (mainRect.Top - workArea.Top >= dw.Height)//top
            {
                dw.Top = mainRect.Top - dw.Height;
                if (mainRect.Left + dw.Width <= workArea.Right)
                {
                    dw.Left = mainRect.Left;
                }
                else
                {
                    dw.Left = mainRect.Right - dw.Width;
                }
            }
            else//left or right
            {
                if (mainRect.Right + dw.Width <= workArea.Right)//right
                {
                    dw.Left = mainRect.Right;
                }
                else
                {
                    dw.Left = mainRect.Left - dw.Width;//left
                }
                if (mainRect.Top + dw.Height <= workArea.Bottom)
                {
                    dw.Top = mainRect.Top;
                }
                else
                {
                    dw.Top = workArea.Bottom - dw.Height;
                }
            }
        }
        #endregion
        private const double CompactHeight = 94;
        private const double ExpandedHeight = 322;
        private const double GraphHeight = 123;
        private void ApplyMonitorLayout(bool compact, bool graph)
        {
            M1.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            M2.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
            M3.Visibility = graph ? Visibility.Visible : Visibility.Collapsed;
            R0.Height = graph ? GridLength.Auto : new GridLength(0);
            R1.Height = compact ? GridLength.Auto : new GridLength(0);
            R2.Height = compact ? new GridLength(0) : GridLength.Auto;
            LayoutRoot.Height = (compact ? CompactHeight : ExpandedHeight) + (graph ? GraphHeight : 0);
        }

        public void ShowChart()
        {
            bool graph = M3.Visibility != Visibility.Visible;
            ApplyMonitorLayout(M2.Visibility == Visibility.Visible, graph);
            Program.WriteSetting("Chart", graph ? "1" : "0");
            UpdateWindowSize();
        }

        public void Chart(bool show)
        {
            ApplyMonitorLayout(M2.Visibility == Visibility.Visible, show);
        }
        private void Window_Deactivated(object sender, EventArgs e)
        {
            //this.Hide();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.Hide();
                Program.WriteSetting("Hiden", "1");
            }
        }
        private void CreateAndHideWindow()
        {
            // Ensure the Win32 and WPF windows are created to fix first show issues with DPI Scaling
            Opacity = 0;
            Show();
            Hide();
            Opacity = 1;
        }
        private void CreateAndShowWindow()
        {
            // Ensure the Win32 and WPF windows are created to fix first show issues with DPI Scaling
            Opacity = 0;
            Show();
            Opacity = 1;
            UpdateTheme();
            //UpdateWindowPosition();
        }
        void TrayIcon_Invoked()
        {
            if (this.Visibility == Visibility.Visible)
            {
                this.Hide(); Program.WriteSetting("Hiden", "1");
            }
            else
            {
                UpdateTheme();
                //UpdateWindowPosition();
                this.Show(); Program.WriteSetting("Hiden", "0");
            }
        }
        #region theme
        private void UpdateTheme()
        {
            // Call UpdateTheme before UpdateWindowPosition in case sizes change with the theme.
            if (App.IsWindows8orhigher())
            {
                ThemeService.UpdateThemeResources(Resources);
                if (ThemeService.IsWindowTransparencyEnabled)
                {
                    BlurWindowExtensions.EnableBlur(this);
                }
                else
                {
                    BlurWindowExtensions.DisableBlur(this);
                }
            }
            else
            {
                BlurWindowExtensions.SetGlass(this);
                SolidColorBrush Color =(SolidColorBrush) FindResource("WindowForeground");
                Color.Color=Colors.White; GBlur.Visibility = Visibility.Visible;
            }
                
        }
        private void UpdateWindowSize()
        {
            LayoutRoot.UpdateLayout();
            LayoutRoot.Measure(new Size(Math.Max(MinWidth, Width), MaxHeight));
            if(LayoutRoot.DesiredSize.Height> Height)
            {
                Top = Top - LayoutRoot.DesiredSize.Height + Height;
            }
            else
            {
                Top = Top +  Height- LayoutRoot.DesiredSize.Height;
            }
            Height = LayoutRoot.DesiredSize.Height;

        }
        public void UpdateWindowPosition()
        {
            LayoutRoot.UpdateLayout();
            LayoutRoot.Measure(new Size(Math.Max(MinWidth, Width), MaxHeight));
            Height = LayoutRoot.DesiredSize.Height;
            var taskbarState = TaskbarService.GetWinTaskbarState();
            switch (taskbarState.TaskbarPosition)
            {
                case TaskbarPosition.Left:
                    Left = (taskbarState.TaskbarSize.right / this.DpiWidthFactor());
                    Top = (taskbarState.TaskbarSize.bottom / this.DpiHeightFactor()) - Height;
                    break;
                case TaskbarPosition.Right:
                    Left = (taskbarState.TaskbarSize.left / this.DpiWidthFactor()) - Width;
                    Top = (taskbarState.TaskbarSize.bottom / this.DpiHeightFactor()) - Height;
                    break;
                case TaskbarPosition.Top:
                    Left = (taskbarState.TaskbarSize.right / this.DpiWidthFactor()) - Width;
                    Top = (taskbarState.TaskbarSize.bottom / this.DpiHeightFactor());
                    break;
                case TaskbarPosition.Bottom:
                    Left = (taskbarState.TaskbarSize.right / this.DpiWidthFactor()) - Width;
                    Top = (taskbarState.TaskbarSize.top / this.DpiHeightFactor()) - Height;
                    break;
            }
        }
        #endregion

        private void Exclod_Click(object sender, RoutedEventArgs e)
        {
            bool compact = M1.Visibility == Visibility.Visible;
            ApplyMonitorLayout(compact, M3.Visibility == Visibility.Visible);
            Program.WriteSetting("Max", compact ? "1" : "0");
            UpdateWindowSize();
        }

        private void Max(bool compact)
        {
            ApplyMonitorLayout(compact, M3.Visibility == Visibility.Visible);
            UpdateWindowSize();
        }

        // Synthetic VisualQA uses the production XAML but never creates tray/capture/registry state.
        internal PopWindow(bool compact, bool graph)
        {
            _trayIcon = null!;
            InitializeComponent();
            ApplyMonitorLayout(compact, graph);
            Height = LayoutRoot.Height;
            CaptureStatusText.Text = "نمونه آزمایشی";
            lblDownload.Content = "820 KB/s";
            lblUpload.Content = "125 KB/s";
            lblBytesReceived.Content = "1.42 GB";
            lblBytesSent.Content = "286 MB";
            cmbInterface.Items.Add("شبکه نمونه");
            cmbInterface.SelectedIndex = 0;
            lblInterfaceType.Content = "Ethernet";
            labelIPAddress.Content = "—";
            if (graph)
            {
                for (int i = 0; i < 12; i++)
                { Chart1.Downloaded((i % 5 + 2) * 70); Chart1.Uploaded((i % 3 + 1) * 24); }
            }
        }

        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            new WindowSetting().ShowDialog();
        }
        private void VolumeWindow_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                if (oldLeft == Left && oldTop == Top)
                {
                    if (DateTime.Now.Subtract(leftPressTime).TotalMilliseconds < 500)
                    {
                        TryToEdgeShow();
                        detailWindow.OthersWantShow(true);
                    }
                }
                else
                {
                    detailWindow.OthersWantShow(false);
                    Tool.MoveWindowBackToWorkArea(this, windowPadding);
                }
            }
        }


        public void Disposenotification()
        {
            StopConnectionMonitor();
            _trayIcon.Cloce();
        }
        
    }
}
