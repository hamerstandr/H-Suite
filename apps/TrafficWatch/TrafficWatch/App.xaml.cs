using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using TrafficWatch.Extensions;
using TrafficWatch.Properties;
using TrafficWatch.Services.Detail;
using TrafficWatch.Services.Dashboard;
using TrafficWatch.Services.PluginSystem;
using WindowsDesktop;

namespace TrafficWatch
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            H.UI.Glass.Install(TrafficWatch.Services.TrafficPalette.Dark);
            InitializeComponent();
            TrafficWatch.Services.TrafficPalette.Apply(Resources);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--test-toast") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "--test-visual") >= 0) return;
            // Acquire before any history, adapters or capture resources are opened.
            var arguments=Environment.GetCommandLineArgs();
            int restartIndex=Array.IndexOf(arguments,"--restart-after-exit");
            restartAttempt=restartIndex>=0;
            if(restartAttempt && (restartIndex+1>=arguments.Length || !TrafficRestartHandshake.PrepareChild(arguments[restartIndex+1])))return;
            instance=H.Core.SingleInstance.TryEnter("traffic",out instanceRegistration,signalExisting:!restartAttempt,waitForExitMilliseconds:restartAttempt?30000:0);
            if(instance==null)return;
            _History = new History();
            udMap = new UDMap();
            portProcessMap = PortProcessMap.GetInstance();
            portProcessMap.RegisterCustomer(this);
            timer = new System.Timers.Timer
            {
                Interval = 1000,
                AutoReset = true
            };
        }
        private H.Core.SingleInstance? instance;
        private H.Core.SingleInstance.Registration instanceRegistration;
        private bool restartAttempt;
        private readonly PortProcessMap portProcessMap ;
        public bool screenLengthMaxOne = false;
        //public System.Windows.Forms.MenuItem menuExit, menuEdgeHide, menuShowTrayIcon, menuStartOnBoot, menuTransparency, menuAutoUpdate, menuCheckUpdate, menuAbout, History;
        private CaptureManager captureManager;
        private readonly UDMap udMap ;
        int index = 0;
        public static History _History ;
        private readonly System.Timers.Timer timer;
        private View.WelcomeWindow welcomeWindow;
        private readonly CancellationTokenSource startupCancellation = new CancellationTokenSource();
        private bool startupComplete, exiting;
        private readonly StartupStatus startupStatus = new StartupStatus();
        private readonly System.Collections.Generic.List<string> startupWarnings = new();
        internal void StartupPhase(string phase) => startupStatus.Phase(phase);
        internal void StartupWarning(string component, Exception ex) { lock (startupWarnings) startupWarnings.Add(component + ":" + ex.GetType().Name); }
        private CompanionStatus.Publisher? publisher;
        internal string CompanionSummary {get;private set;} = "H Suite • آفلاین";
        
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            if (Array.IndexOf(e.Args,"--test-visual") >= 0)
            {
                ShutdownMode=ShutdownMode.OnExplicitShutdown;
                Dispatcher.InvokeAsync(new Action(()=>VisualFixture.Run(this,e.Args)));
                return;
            }
            if (Array.IndexOf(e.Args, "--test-toast") >= 0)
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Dispatcher.InvokeAsync(new Action(RunToastCheck));
                return;
            }
            if(instance==null){if(!restartAttempt&&instanceRegistration==H.Core.SingleInstance.Registration.Unavailable)H.UI.WindowActivation.ReportUnavailable();Current.Shutdown();return;}
            instance.Listen(()=>Dispatcher.BeginInvoke(new Action(()=>{
                if(exiting)return;
                if(startupComplete && mainWindow!=null){
                    mainWindow.TryToEdgeShow();
                    H.UI.WindowActivation.Show(mainWindow);
                }else H.UI.WindowActivation.Show(welcomeWindow);
            }),System.Windows.Threading.DispatcherPriority.ContextIdle));
            if(TrafficWatch.Properties.Settings.Default.Startup)
                Program.SetStartup();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Init();
        }
        public static Server _Server;
        #region Show Trafick
        private async void Init()
        {
            captureManager = new CaptureManager(udMap);
            welcomeWindow = new View.WelcomeWindow();
            welcomeWindow.Closed += (_, _) => { if (!startupComplete) TryToExit(); };
            welcomeWindow.Show();
            startupStatus.Phase("window-shown");
            var token = startupCancellation.Token;
            try
            {
                // A native driver call cannot reliably be interrupted. One background worker only:
                // cancellation prevents a late result from ever creating another UI or capture session.
                var result = await StartupDeadline.RunAsync(() =>
                {
                    if (!captureManager.InitAndStart(token, startupStatus))
                        throw new InvalidOperationException("Capture device initialization unavailable.");
                    token.ThrowIfCancellationRequested();
                    startupStatus.Phase("dashboard-addons");
                    try { DashboardAddonService.Instance.Initialize(); } catch (Exception ex) { StartupWarning("dashboard-addons", ex); }
                    token.ThrowIfCancellationRequested();
                }, TimeSpan.FromSeconds(15), startupCancellation);
                if (exiting) return;
                if (result != StartupDeadline.Result.Ready)
                {
                    startupStatus.Finish(result.ToString());
                    StopCaptureInBackground();
                    welcomeWindow.Fail(result == StartupDeadline.Result.TimedOut);
                    return;
                }
                startupStatus.Phase("main-view");
                InitViewAndNeedClosedResourcees();
                startupStatus.Phase("companion");
                try
                {
                    publisher = new CompanionStatus.Publisher("traffic",()=>1,
                        online=>CompanionSummary=online?"H Suite | Online":"H Suite | Offline");
                }
                catch (Exception ex) { StartupWarning("companion", ex); }
                startupStatus.Phase("local-server");
                try
                {
                    _Server = new Server();
                    if (Settings.Default.WebServerEnabled) _Server.Start();
                }
                catch (Exception ex) { StartupWarning("local-server", ex); }
                lock (startupWarnings)
                    startupStatus.Phase("monitor-ready", $"warnings={string.Join(",", startupWarnings)}");
                startupStatus.Finish("Ready");
                startupComplete = true;
                MainWindow = mainWindow;
                welcomeWindow.Close();
            }
            catch (Exception ex)
            {
                startupStatus.Error(ex.GetType().Name);
                startupStatus.Finish("Failed");
                Trace.TraceError("TrafficWatch startup: {0}", ex.GetType().Name);
                startupCancellation.Cancel();
                timer.Stop();
                mainWindow?.Hide();
                StopCaptureInBackground();
                if (!exiting) welcomeWindow.Fail(false);
            }
        }
        private void StopCaptureInBackground()
        {
            if (captureManager != null && Interlocked.Exchange(ref captureStopRequested,1) == 0)
                new Thread(captureManager.Stop) { IsBackground = true, Name = "TrafficWatch capture cleanup" }.Start();
        }
        private int captureStopRequested;
        static bool pinUnavailable;
        static Func<bool> desktopSupported = () => VirtualDesktop.IsSupported;

        public static void Pin(Window w)
        {
            if (pinUnavailable) return;
            try
            {
                if (desktopSupported() && !w.IsPinned()) w.Pin();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // Explorer COM and virtual desktop support are optional for all windows.
                pinUnavailable = true;
                Trace.TraceWarning("Desktop pinning disabled: {0}", ex.GetType().Name);
            }
        }

        private async void RunToastCheck()
        {
            try
            {
                int attempts = 0;
                desktopSupported = () => { attempts++; throw new NotSupportedException(); };
                var splash = new View.WelcomeWindow { ShowInTaskbar=false, Opacity=0 };
                splash.Show();
                splash.Fail(true);
                for (int i=0;i<2;i++)
                {
                    var toast = new View.Toster("آزمون اعلان") { ShowInTaskbar=false, Opacity=0 };
                    toast.Show();
                    await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    if (!toast.IsLoaded) throw new InvalidOperationException();
                    toast.Close();
                }
                splash.Close();
                Shutdown(attempts==1 && pinUnavailable ? 0 : 2);
            }
            catch (Exception ex) { Trace.TraceError(ex.GetType().Name); Shutdown(1); }
        }
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        //private void PinAllVirtualDesktop()
        //{
        //       var appId = ApplicationHelper.GetAppId(GetForegroundWindow());
        //    if (!VirtualDesktop.IsPinnedApplication(appId))
        //    {
        //       VirtualDesktop.PinApplication(appId);
        //    }
        //    //(VirtualDesktop.IsPinnedApplication(appId) ? VirtualDesktop.UnpinApplication : (Action<string>)VirtualDesktop.PinApplication)(appId);
        //}
        private int pendingTick;
        private async void Timer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (Interlocked.Exchange(ref pendingTick, 1) != 0) return;
            try
            {
            UDStatistic statistics = udMap.NextStatistic(10, portProcessMap);
            Usage.Add(statistics.All, statistics.timeSpan);
            await Dispatcher.InvokeAsync(new Action(() =>
            {
                mainWindow.NewData(statistics);
                mainWindow.ToolTip = CompanionSummary;
                
                _History.Add(statistics, DateTime.Now);
                if (index == 300)//5 minet
                {
                    index = -1;
                    _History.Save();
                }
                index++;
            }));
            }
            catch (Exception ex) { Debug.WriteLine(ex.GetType().Name); }
            finally { Interlocked.Exchange(ref pendingTick, 0); }
        }
        public static bool IsWindows8orhigher()
        {
            Version win8version = new Version(6, 2, 9200, 0);
            
            if (Environment.OSVersion.Platform == PlatformID.Win32NT &&
                Environment.OSVersion.Version >= win8version)
            {
                // its win8 or higher.
                return true;
            }
            else
                return false;
        }
        protected override void OnExit(ExitEventArgs e)
        {
            // The capture worker may still be returning from native cleanup. Retain the
            // mutex through the end of the owning UI thread; Windows releases it at exit.
            base.OnExit(e);
        }
        public void NeedPortProcessMap(object sender, bool need)
        {
            if (need)
            {
                portProcessMap.RegisterCustomer(sender);
            }
            else
            {
                portProcessMap.UnRegisterCustomer(sender);
            }
        }
        public void TryToExit()
        {
            if (exiting) return;
            exiting = true;
            startupStatus.Finish("Cancelled");
            startupCancellation.Cancel();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            SystemParameters.StaticPropertyChanged -= SystemParameters_StaticPropertyChanged;
            timer.Stop();
            portProcessMap.UnRegisterCustomer(this);
            if (mainWindow != null)
            {
                try { mainWindow.RegisterAppBar(false); mainWindow.Disposenotification(); }
                catch (Exception ex) { Trace.TraceError("TrafficWatch shutdown: {0}", ex.GetType().Name); }
            }
            try { _Server?.Abort(); publisher?.Dispose(); }
            catch (Exception ex) { Trace.TraceError("TrafficWatch shutdown: {0}", ex.GetType().Name); }
            StopCaptureInBackground();
            // Keep the instance until normal shutdown; restart cannot overlap active capture.
            Shutdown();
        }
        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            CheckScreenCount();
        }
        private void CheckScreenCount()
        {
            if (System.Windows.Forms.Screen.AllScreens.Length != 1)
            {
                if (!screenLengthMaxOne)
                {
                    screenLengthMaxOne = true;
                    Control.TrayIcon.WindowMenuEdgeHideEnabled = false;
                    PopWindow.Me.TryToEdgeShow();
                }
            }
            else
            {
                if (screenLengthMaxOne)
                {
                    screenLengthMaxOne = false;
                    Control.TrayIcon.WindowMenuEdgeHideEnabled = true;
                    PopWindow.Me.TryToEdgeHide();
                }
            }
        }
        PopWindow mainWindow;
        private void SystemParameters_StaticPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "WorkArea")
            {
                Tool.MoveWindowBackToWorkArea(PopWindow.Me, PopWindow.Me.windowPadding);
            }
        }
        private void InitViewAndNeedClosedResourcees()
        {
            StartupPhase("main-view-construction");
            mainWindow = new PopWindow();
            StartupPhase("main-view-position");
            if (Settings.Default.MainWindowLeft > -200000 && Settings.Default.MainWindowTop > -200000)
            {
                mainWindow.Left = Settings.Default.MainWindowLeft;
                mainWindow.Top = Settings.Default.MainWindowTop;
                Dispatcher.InvokeAsync(new Action(() =>
                {
                    Tool.MoveWindowBackToWorkArea(mainWindow, mainWindow.windowPadding);
                    mainWindow.isEdgeHide = true;
                    mainWindow.TryToEdgeShow();
                    mainWindow.TryToEdgeHide();
                }));
            }
            else
            {
                Dispatcher.InvokeAsync(new Action(() =>
                {
                    mainWindow.isEdgeHide = true;
                    mainWindow.TryToEdgeShow();
                    mainWindow.TryToEdgeHide();
                    mainWindow.UpdateWindowPosition();
                }));
            }
            StartupPhase("main-view-show");
            mainWindow.Show();
            StartupPhase("main-view-display-events");
            try
            {
                CheckScreenCount();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
                SystemParameters.StaticPropertyChanged += SystemParameters_StaticPropertyChanged;
            }
            catch (Exception ex) { StartupWarning("display-events", ex); }
            timer.Elapsed += Timer_Elapsed;
            timer.Enabled = true;
        }
#endregion
    }
}
