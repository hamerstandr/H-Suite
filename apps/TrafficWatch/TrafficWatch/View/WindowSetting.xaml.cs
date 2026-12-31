using TrafficWatch.Services;
using TrafficWatch.Services.Dashboard;
using TrafficWatch.Models.Dashboard;
using System;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Media;
using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using System.ComponentModel;
using System.Windows.Data;
using System.Threading.Tasks;
using TrafficWatch.Services.Detail;

namespace TrafficWatch
{
    /// <summary>
    /// Interaction logic for WindowSetting.xaml
    /// </summary>
    public partial class WindowSetting : Window
    {
        private readonly DashboardAddonService _addonService;
        private Server _server;
        private readonly bool trafficLayoutOnly;
        private bool refreshingUsage, processActionBusy, trafficWindowClosed;
        private string? checkedUsageKey;
        private bool checkedUsageAllowed;
        private int usageSelectionGeneration;
        private TrafficUsageRow[] lastUsageRows=Array.Empty<TrafficUsageRow>();
        private HashSet<string> lastFreshUsageKeys=new();
        private ScrollViewer? usageScrollViewer;
        private ContextMenu? selectedUsageContextMenu;
        private MenuItem? contextNormal,contextForce;
        private string? contextTargetKey;
        
        public WindowSetting() : this(false) { }
        internal WindowSetting(bool layoutOnly)
        {
            trafficLayoutOnly=layoutOnly;
            InitializeComponent();
            H.UI.Glass.Attach(this,TrafficPalette.Dark);
            if(layoutOnly)return;
            Violet.IsChecked=H.Core.Bus.Violet;
            RefreshUsage();
            ShareCompanionStatus.IsChecked = H.Core.Bus.Enabled;
            var refresh = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            refresh.Tick += (_,_)=> { if (IsActive && WindowState != WindowState.Minimized && UsageTable.IsVisible && !UsageSearch.IsKeyboardFocusWithin && !processActionBusy && selectedUsageContextMenu?.IsOpen!=true) RefreshUsage(); };
            refresh.Tick += (_, _) => { ShareCompanionStatus.IsChecked=H.Core.Bus.Enabled; LiveCompanions.Text = ((App)Application.Current).CompanionSummary; };
            Loaded += (_, _) => refresh.Start();
            Activated += (_,_)=> { if(UsageTable.IsVisible) RefreshUsage(); };
            UsageSearch.LostKeyboardFocus += (_,_)=> { if(UsageTable.IsVisible) RefreshUsage(); };
            Unloaded += (_, _) => refresh.Stop();
            _addonService = DashboardAddonService.Instance;
            
            // ثبت هندلر رویداد تغییر وضعیت افزونه
            _addonService.OnAddonStateChanged += OnAddonStateChanged_Handler;
            Closed += (_, _) => { trafficWindowClosed=true; usageSelectionGeneration++; refresh.Stop(); _addonService.OnAddonStateChanged -= OnAddonStateChanged_Handler; };
            
            Init();
            Network();
            LoadAddonsList();
            LoadDashboardSettings();
            loadingSettings=false;
            LoadServerInfo();
            UpdateActiveAddonsTab();
            try { App.Pin(this); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("TrafficWatch settings desktop integration: {0}", ex.GetType().Name); }
            //CmbInterface
        }
        
        private static T? FindVisual<T>(DependencyObject root) where T:DependencyObject
        {
            if (root is T result) return result;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                if(FindVisual<T>(VisualTreeHelper.GetChild(root,i)) is T child)return child;
            return null;
        }

        private void RefreshUsage(TrafficUsageRow[]? fixture=null)
        {
            if(UsageTable==null||UsageSearch==null||UsageCount==null||UsageEmpty==null)return;
            var rows=fixture??Usage.Snapshot();
            var freshKeys=rows.Where(x=>x.Recent).Select(x=>Usage.Key(x.Identity,x.ProcessId)).ToHashSet();
            if(fixture==null && UsageTable.ItemsSource!=null && rows.SequenceEqual(lastUsageRows) && freshKeys.SetEquals(lastFreshUsageKeys)) { BeginUsageAssessment(false); return; }
            lastUsageRows=rows;lastFreshUsageKeys=freshKeys;
            var previous=UsageTable.SelectedItem as TrafficUsageRow;
            var oldView=UsageTable.ItemsSource as ICollectionView;
            var sorts=oldView?.SortDescriptions.ToArray() ?? Array.Empty<SortDescription>();
            var columnSorts=UsageTable.Columns.Select(column=>column.SortDirection).ToArray();
            var viewer=usageScrollViewer??=FindVisual<ScrollViewer>(UsageTable);
            double vertical=viewer?.VerticalOffset??0, horizontal=viewer?.HorizontalOffset??0;
            var view=new ListCollectionView(rows);
            view.Filter=value=>value is TrafficUsageRow row&&Usage.Matches(row,UsageSearch.Text);
            foreach(var sort in sorts)view.SortDescriptions.Add(sort);
            refreshingUsage=true;
            try
            {
                UsageTable.ItemsSource=view;
                for(int i=0;i<UsageTable.Columns.Count&&i<columnSorts.Length;i++)UsageTable.Columns[i].SortDirection=columnSorts[i];
                if(previous!=null)
                    UsageTable.SelectedItem=view.Cast<TrafficUsageRow>().FirstOrDefault(row=>Usage.SameRow(row,previous));
                if(viewer!=null){viewer.ScrollToVerticalOffset(vertical);viewer.ScrollToHorizontalOffset(horizontal);}
            }
            finally{refreshingUsage=false;}
            UpdateUsageCount(view);
            UpdateSelectionPanel();
            if(!trafficLayoutOnly)BeginUsageAssessment(false);
        }
        private void UpdateUsageCount(ICollectionView view)
        {
            int visible=view.Cast<object>().Count();
            int total=view.SourceCollection.Cast<object>().Count();
            UsageCount.Text=$"{visible:N0} از {total:N0} ردیف همین نشست • حداکثر ۱۰۲۴ ردیف";
            UsageEmpty.Visibility=visible==0?Visibility.Visible:Visibility.Collapsed;
            UsageEmpty.Text=total==0?"هنوز دادهٔ قابل نمایش وجود ندارد.":"ردیفی با این جستجو پیدا نشد.";
        }
        private void UsageSearch_Changed(object sender,TextChangedEventArgs e)
        {
            if(UsageTable?.ItemsSource is not ICollectionView view)return;
            view.Refresh();UpdateUsageCount(view);
            if(!trafficLayoutOnly)BeginUsageAssessment(true);
        }
        private void RefreshUsage_Click(object sender,RoutedEventArgs e){if(!trafficLayoutOnly){checkedUsageKey=null;RefreshUsage();}}
        private void UsageSelection_Changed(object sender,SelectionChangedEventArgs e)
        {if(!refreshingUsage){UpdateSelectionPanel();if(!trafficLayoutOnly)BeginUsageAssessment(true);}}
        private void UpdateSelectionPanel()
        {
            if(UsageSelectionPanel==null||UsageSelectedName==null||UsageTable==null)return;
            var row=UsageTable.SelectedItem as TrafficUsageRow;
            UsageSelectionPanel.Visibility=row==null?Visibility.Collapsed:Visibility.Visible;
            UsageSelectedName.Text=row==null?"":$"{row.Application} · PID {row.PidText}";
        }
        private void UsageTable_RightClick(object sender,MouseButtonEventArgs e)
        {
            if(e.OriginalSource is not DependencyObject source)return;
            var row=ItemsControl.ContainerFromElement(UsageTable,source) as DataGridRow;
            if(row?.Item is not TrafficUsageRow item)return;
            UsageTable.SelectedItem=item; UpdateSelectionPanel();
            if(selectedUsageContextMenu is not null)selectedUsageContextMenu.IsOpen=false;
            selectedUsageContextMenu=CreateUsageMenu(item);selectedUsageContextMenu.PlacementTarget=row;selectedUsageContextMenu.IsOpen=true;e.Handled=true;
        }
        internal ContextMenu CreateUsageMenu(TrafficUsageRow item)
        {
            var menu=new ContextMenu{FlowDirection=FlowDirection,MinWidth=220,Foreground=(Brush)FindResource("TrafficInk"),Background=(Brush)FindResource("TrafficSurface"),BorderBrush=(Brush)FindResource("TrafficRim")};
            menu.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("Control/MenuThame.xaml",UriKind.Relative)});
            menu.Style=(Style)menu.FindResource("ContextMenuDarkOnly");var menuItemStyle=(Style)menu.FindResource("MenuItemDarkOnly");
            contextTargetKey=Usage.Key(item.Identity,item.ProcessId);
            bool SameTarget()=>UsageTable.SelectedItem is TrafficUsageRow current && Usage.SameRow(item,current);
            var caption=new MenuItem{Header=new TextBlock{Text=$"{item.Application} · PID {item.PidText}",Foreground=(Brush)FindResource("TrafficMuted"),FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=260},IsEnabled=false};
            var settings=new MenuItem{Header="تنظیمات پایش شبکه"};
            settings.Click+=ProcessSettings_Click;
            contextNormal=new MenuItem{Header="بستن عادی",IsEnabled=checkedUsageAllowed&&item.Recent};
            contextNormal.Click+=(_,_)=> { if(SameTarget())RequestProcessClose(LocalCloseMode.Graceful); };
            contextForce=new MenuItem{Header="پایان اجباری",IsEnabled=checkedUsageAllowed&&item.Recent};if(contextForce.IsEnabled)contextForce.Foreground=(Brush)FindResource("TrafficSend");
            contextForce.Click+=(_,_)=> { if(SameTarget())RequestProcessClose(LocalCloseMode.Force); };
            foreach(var option in new[]{caption,settings,contextNormal,contextForce}){option.Style=menuItemStyle;menu.Items.Add(option);}
            menu.Closed+=(_,_)=>{if(ReferenceEquals(selectedUsageContextMenu,menu)){selectedUsageContextMenu=null;contextNormal=null;contextForce=null;contextTargetKey=null;}};
            return menu;
        }
        private void ProcessSettings_Click(object sender,RoutedEventArgs e)
        {
            // No external process settings are launched. This is TrafficWatch's own monitoring configuration.
            SettingsTabs.SelectedIndex=1;
        }
        private void SetUsageControls(bool enabled,string text)
        {
            if(CloseProcessButton==null||ForceProcessButton==null||UsageSelectionState==null)return;
            CloseProcessButton.IsEnabled=enabled;ForceProcessButton.IsEnabled=enabled;
            if(contextNormal!=null)contextNormal.IsEnabled=enabled;if(contextForce!=null){contextForce.IsEnabled=enabled;if(enabled)contextForce.Foreground=(Brush)FindResource("TrafficSend");else contextForce.ClearValue(System.Windows.Controls.Control.ForegroundProperty);}
            UsageSelectionState.Text=text;AutomationProperties.SetHelpText(CloseProcessButton,text);AutomationProperties.SetHelpText(ForceProcessButton,enabled?text+" پایان اجباری ممکن است دادهٔ ذخیره‌نشده را از بین ببرد.":text);
        }
        private async void BeginUsageAssessment(bool force)
        {
            if(trafficLayoutOnly||trafficWindowClosed||processActionBusy||UsageTable==null)return;
            var row=UsageTable.SelectedItem as TrafficUsageRow;
            if(row?.Identity==null||!row.Recent)
            {
                usageSelectionGeneration++;checkedUsageKey=null;checkedUsageAllowed=false;
                SetUsageControls(false,row==null?"یک ردیف زنده را انتخاب کنید.":"این ردیف تاریخی یا تأییدنشده است؛ فقط قابل مشاهده است.");return;
            }
            var identity=row.Identity;
            string key=Usage.Key(identity,row.ProcessId);
            if(!force&&checkedUsageKey==key)return;
            checkedUsageKey=key;checkedUsageAllowed=false;
            int generation=++usageSelectionGeneration;
            SetUsageControls(false,"در حال بررسی هویت، نشست و ایمنی پردازش…");
            ProcessActionResult result;
            try { result=await Task.Run(()=>LocalProcessControl.Assess(identity)); }
            catch { if(!trafficWindowClosed&&generation==usageSelectionGeneration){checkedUsageKey=null;checkedUsageAllowed=false;SetUsageControls(false,"بررسی ایمنی انجام نشد؛ دوباره انتخاب کنید.");} return; }
            if(trafficWindowClosed||generation!=usageSelectionGeneration||processActionBusy)return;
            if(UsageTable.SelectedItem is not TrafficUsageRow selected||!selected.Recent||selected.Identity==null||!identity.Matches(selected.Identity))
            {checkedUsageKey=null;SetUsageControls(false,"پردازش یا انتخاب تغییر کرده است؛ دوباره انتخاب کنید.");return;}
            checkedUsageAllowed=result.Allowed;SetUsageControls(result.Allowed,result.Message);
        }
        private void CloseProcess_Click(object sender,RoutedEventArgs e)=>RequestProcessClose(LocalCloseMode.Graceful);
        private void ForceProcess_Click(object sender,RoutedEventArgs e)=>RequestProcessClose(LocalCloseMode.Force);
        private async void RequestProcessClose(LocalCloseMode mode)
        {
            if(trafficLayoutOnly||trafficWindowClosed||processActionBusy||!checkedUsageAllowed||
                UsageTable.SelectedItem is not TrafficUsageRow row||!row.Recent||row.Identity is not {} id||checkedUsageKey!=Usage.Key(id,row.ProcessId))return;
            string title=mode==LocalCloseMode.Force?"تأیید پایان اجباری":"تأیید بستن عادی";
            string explanation=mode==LocalCloseMode.Force?
                "فقط همان پردازش پایان می‌یابد. داده‌های ذخیره‌نشده ممکن است از دست بروند. پردازش‌های فرزند یا هم‌نام بسته نمی‌شوند.":
                "درخواست بستن عادی به پنجره برنامه ارسال می‌شود. ممکن است برنامه درباره ذخیره‌سازی سؤال کند؛ پایان اجباری خودکار نیست.";
            string text=$"برنامه: {id.Name}\nPID: {id.Pid}\n\n{explanation}\n\nادامه می‌دهید؟";
            if(MessageBox.Show(this,text,title,MessageBoxButton.YesNo,mode==LocalCloseMode.Force?MessageBoxImage.Warning:MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)
            {UsageActionResult.Text="لغو شد؛ هیچ اقدامی انجام نشد.";return;}
            if(trafficWindowClosed||processActionBusy||!checkedUsageAllowed||UsageTable.SelectedItem is not TrafficUsageRow latest||latest.Identity==null||!id.Matches(latest.Identity)||checkedUsageKey!=Usage.Key(latest.Identity,latest.ProcessId)||!Usage.Snapshot().Any(current=>current.Recent&&current.Identity!=null&&id.Matches(current.Identity)))
            {UsageActionResult.Text="انتخاب یا دادهٔ تازه تغییر کرده است؛ هیچ اقدامی انجام نشد.";return;}
            processActionBusy=true;checkedUsageAllowed=false;usageSelectionGeneration++;
            SetUsageControls(false,"در حال بررسی دوبارهٔ هویت و ارسال درخواست محلی…");
            try
            {
                var result=await Task.Run(()=>LocalProcessControl.Execute(id,mode,true));
                if(!trafficWindowClosed)UsageActionResult.Text=result.Message;
            }
            finally
            {
                processActionBusy=false;checkedUsageKey=null;
                if(!trafficWindowClosed)RefreshUsage();
            }
        }
        internal void SetUsageFixture(TrafficUsageRow[] rows)
        { if(trafficLayoutOnly)RefreshUsage(rows); }

        /// <summary>
        /// بارگذاری تنظیمات داشبورد از Settings
        /// </summary>
        private void PickGlass(object sender,RoutedEventArgs e) => H.Core.Bus.SetViolet(Violet.IsChecked==true);
        private async void SuiteCommand(object sender,RoutedEventArgs e)
        {
            var button=(Button)sender;
            button.IsEnabled=false;
            try {
                var command=(H.Core.ActionCode)byte.Parse((string)button.Tag);
                ResultLabel.Text=await H.Core.Bus.Send(command) ? "فرمان پذیرفته شد." : "اشتراک‌گذاری، برنامه‌های فعال و موارد مجاز را بررسی کنید.";
            } catch(Exception ex) { ResultLabel.Text=ex.Message; }
            finally { button.IsEnabled=true; }
        }
        private bool loadingSettings = true;
        private void LoadDashboardSettings()
        {
            chkWebServerEnabled.IsChecked = Properties.Settings.Default.WebServerEnabled;
            txtPort.Text = Properties.Settings.Default.HttpPort.ToString();
            chkSecurityEnabled.IsChecked = Properties.Settings.Default.SecurityEnabled;
            txtSecurityToken.Text = Properties.Settings.Default.SecurityToken;
            txtAllowedIPs.Text = "127.0.0.1";
            txtAllowedIPs.IsReadOnly = true;
            
            UpdateAccessInfo();
        }
        
        /// <summary>
        /// بروزرسانی اطلاعات دسترسی
        /// </summary>
        private void UpdateAccessInfo()
        {
            if (!chkWebServerEnabled.IsChecked.HasValue || !chkWebServerEnabled.IsChecked.Value)
            {
                txtAccessInfo.Text = "سرور غیرفعال است؛ برای مشاهده نشانی محلی، آن را فعال کنید.";
                return;
            }
            
            try
            {
                int port = int.Parse(txtPort.Text);

                string localIp = "127.0.0.1";
                
                txtAccessInfo.Text = $"سرور فعال است.\n\n" +
                                   $"نشانی محلی: http://127.0.0.1:{port}/state/\n" +
                                    "فقط همین رایانه؛ اتصال از شبکه محلی فعال نیست.";
            }
            catch
            {
                txtAccessInfo.Text = "شماره درگاه نامعتبر است.";
            }
        }
        
        /// <summary>
        /// دریافت آدرس IP محلی
        /// </summary>
        private string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "Unknown";
        }
        
        /// <summary>
        /// بارگذاری لیست افزونه‌ها در تب Addons
        /// </summary>
        private void LoadAddonsList()
        {
            AddonsListPanel.Children.Clear();
            
            var addons = _addonService.GetAllAddons();
            
            foreach (var addon in addons)
            {
                var addonControl = CreateAddonControl(addon);
                AddonsListPanel.Children.Add(addonControl);
            }
        }
        
        /// <summary>
        /// بروزرسانی تب افزونه‌های فعال
        /// </summary>
        private void UpdateActiveAddonsTab()
        {
            ActiveAddonsPanel.Children.Clear();
            
            var enabledAddons = _addonService.GetEnabledAddons();
            
            if (enabledAddons.Count == 0)
            {
                ActiveAddonsPanel.Children.Add(new TextBlock
                {
                    Text = "No active addons",
                    Foreground = Brushes.Gray,
                    FontStyle = FontStyles.Italic
                });
                return;
            }
            
            foreach (var addon in enabledAddons)
            {
                var border = new Border
                {
                    BorderBrush = Brushes.Green,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Margin = new Thickness(0, 0, 0, 10),
                    Padding = new Thickness(10),
                    Background = Brushes.LightGreen
                };
                
                var stackPanel = new StackPanel();
                stackPanel.Children.Add(new TextBlock
                {
                    Text = addon.Name,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Foreground = Brushes.DarkGreen
                });
                
                stackPanel.Children.Add(new TextBlock
                {
                    Text = addon.Description,
                    FontSize = 12,
                    Foreground = Brushes.DarkGreen,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                });
                
                stackPanel.Children.Add(new TextBlock
                {
                    Text = $"Status: Active | Version: {addon.Version}",
                    FontSize = 11,
                    Foreground = Brushes.Green,
                    Margin = new Thickness(0, 5, 0, 0)
                });
                
                border.Child = stackPanel;
                ActiveAddonsPanel.Children.Add(border);
            }
        }
        
        /// <summary>
        /// بارگذاری اطلاعات سرور
        /// </summary>
        private void LoadServerInfo()
        {
            try
            {
                bool isServerEnabled = Properties.Settings.Default.WebServerEnabled;
                int port = Properties.Settings.Default.HttpPort;
                string localIp = "127.0.0.1";
                
                if (isServerEnabled)
                {
                    txtServerStatus.Text = "سرور فعال";
                    txtServerStatus.Foreground = Brushes.Green;
                    txtServerPort.Text = $"Port: {port}";
                    txtServerIP.Text = $"نشانی محلی: {localIp}";
                }
                else
                {
                    txtServerStatus.Text = "سرور متوقف";
                    txtServerStatus.Foreground = Brushes.Red;
                    txtServerPort.Text = $"درگاه تنظیم‌شده: {port}";
                    txtServerIP.Text = $"نشانی محلی: {localIp}";
                }
            }
            catch (Exception ex)
            {
                txtServerStatus.Text = "Error: " + ex.Message;
                txtServerStatus.Foreground = Brushes.Red;
            }
        }
        
        /// <summary>
        /// ایجاد کنترل UI برای یک افزونه با قابلیت تنظیمات خاص
        /// </summary>
        private Border CreateAddonControl(AddonInfo addon)
        {
            var border = new Border
            {
                BorderBrush = (Brush)FindResource("WindowForeground"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(10)
            };
            
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            // اطلاعات افزونه
            var infoStack = new StackPanel();
            infoStack.Children.Add(new TextBlock
            {
                Text = addon.Name,
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Foreground = (Brush)FindResource("WindowForeground")
            });
            
            infoStack.Children.Add(new TextBlock
            {
                Text = addon.Description,
                FontSize = 12,
                Foreground = Brushes.Gray,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 5)
            });
            
            var statusText = addon.IsInstalled ? "Installed" : "Not Installed";
            var statusColor = addon.IsInstalled ? Brushes.Green : Brushes.Red;
            
            infoStack.Children.Add(new TextBlock
            {
                Text = $"Status: {statusText} | Version: {addon.Version}",
                FontSize = 11,
                Foreground = statusColor
            });
            
            Grid.SetColumn(infoStack, 0);
            Grid.SetRow(infoStack, 0);
            
            // دکمه فعال/غیرفعال
            var toggleButton = new CheckBox
            {
                Content = "Enabled",
                IsChecked = addon.IsEnabled && addon.IsInstalled,
                IsEnabled = addon.IsInstalled,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            
            toggleButton.Checked += (s, e) =>
            {
                _addonService.SetAddonEnabled(addon.Id, true);
            };
            
            toggleButton.Unchecked += (s, e) =>
            {
                _addonService.SetAddonEnabled(addon.Id, false);
            };
            
            Grid.SetColumn(toggleButton, 1);
            Grid.SetRow(toggleButton, 0);
            
            // دکمه تنظیمات خاص افزونه
            var settingsButton = new Button
            {
                Content = "Settings",
                Width = 80,
                Height = 25,
                Margin = new Thickness(10, 10, 0, 0),
                IsEnabled = addon.IsInstalled
            };
            
            settingsButton.Click += (s, e) =>
            {
                ShowAddonSettings(addon);
            };
            
            Grid.SetColumn(settingsButton, 0);
            Grid.SetRow(settingsButton, 1);
            Grid.SetColumnSpan(settingsButton, 2);
            
            grid.Children.Add(infoStack);
            grid.Children.Add(toggleButton);
            grid.Children.Add(settingsButton);
            
            border.Child = grid;
            
            return border;
        }
        
        /// <summary>
        /// نمایش پنجره تنظیمات خاص برای یک افزونه
        /// </summary>
        private void ShowAddonSettings(AddonInfo addon)
        {
            var settingsWindow = new Window
            {
                Title = $"{addon.Name} - Settings",
                Width = 400,
                Height = 300,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };
            
            var scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            
            var stackPanel = new StackPanel
            {
                Margin = new Thickness(15)
            };
            
            stackPanel.Children.Add(new TextBlock
            {
                Text = $"Settings for {addon.Name}",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            });
            
            // نمایش تنظیمات موجود
            if (addon.Settings != null && addon.Settings.Count > 0)
            {
                foreach (var setting in addon.Settings)
                {
                    var settingPanel = new StackPanel
                    {
                        Margin = new Thickness(0, 0, 0, 10)
                    };
                    
                    settingPanel.Children.Add(new TextBlock
                    {
                        Text = setting.Key,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 0, 0, 5)
                    });
                    
                    if (setting.Value is bool boolValue)
                    {
                        var checkBox = new CheckBox
                        {
                            Content = "Enabled",
                            IsChecked = boolValue,
                            Tag = setting.Key
                        };
                        
                        checkBox.Checked += (s, e) =>
                        {
                            addon.Settings[setting.Key] = true;
                            _addonService.UpdateAddonSettings(addon.Id, addon.Settings);
                        };
                        
                        checkBox.Unchecked += (s, e) =>
                        {
                            addon.Settings[setting.Key] = false;
                            _addonService.UpdateAddonSettings(addon.Id, addon.Settings);
                        };
                        
                        settingPanel.Children.Add(checkBox);
                    }
                    else if (setting.Value is int intValue)
                    {
                        var textBox = new TextBox
                        {
                            Text = intValue.ToString(),
                            Width = 100,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Tag = setting.Key
                        };
                        
                        textBox.LostFocus += (s, e) =>
                        {
                            if (int.TryParse(textBox.Text, out int value))
                            {
                                addon.Settings[setting.Key] = value;
                                _addonService.UpdateAddonSettings(addon.Id, addon.Settings);
                            }
                        };
                        
                        settingPanel.Children.Add(textBox);
                    }
                    else
                    {
                        var textBox = new TextBox
                        {
                            Text = setting.Value?.ToString() ?? "",
                            Width = 200,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Tag = setting.Key
                        };
                        
                        textBox.LostFocus += (s, e) =>
                        {
                            addon.Settings[setting.Key] = textBox.Text;
                            _addonService.UpdateAddonSettings(addon.Id, addon.Settings);
                        };
                        
                        settingPanel.Children.Add(textBox);
                    }
                    
                    stackPanel.Children.Add(settingPanel);
                }
            }
            else
            {
                stackPanel.Children.Add(new TextBlock
                {
                    Text = "No specific settings available for this addon.",
                    Foreground = Brushes.Gray,
                    FontStyle = FontStyles.Italic
                });
            }
            
            // دکمه ذخیره و بستن
            var closeButton = new Button
            {
                Content = "Close",
                Width = 100,
                Height = 30,
                Margin = new Thickness(0, 15, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            
            closeButton.Click += (s, e) =>
            {
                settingsWindow.Close();
            };
            
            stackPanel.Children.Add(closeButton);
            scrollViewer.Content = stackPanel;
            settingsWindow.Content = scrollViewer;
            
            settingsWindow.ShowDialog();
        }
        
        private sealed record InterfaceSnapshot(string Name, long? Sent, long? Received);
        private bool settingsClosed;

        private async void Network()
        {
            AdapterStatusText.Text = "در حال بررسی رابط‌های شبکه…";
            Closed += (_,_) => settingsClosed = true;
            try
            {
                var snapshots = await System.Threading.Tasks.Task.Run(() =>
                {
                    var items = new List<InterfaceSnapshot>();
                    foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        try
                        {
                            if (!adapter.SupportsMulticast) continue;
                            var statistics = adapter.GetIPv4Statistics();
                            items.Add(new InterfaceSnapshot(adapter.Name, statistics.BytesSent, statistics.BytesReceived));
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Trace.TraceWarning("TrafficWatch interface totals: {0}", ex.GetType().Name);
                            items.Add(new InterfaceSnapshot(adapter.Name, null, null));
                        }
                    }
                    return items;
                });
                if (settingsClosed) return;
                CmbInterface.ItemsSource = snapshots;
                if (snapshots.Count > 0) CmbInterface.SelectedIndex = 0;
                AdapterStatusText.Text = snapshots.Count > 0
                    ? "مقادیر تجمعی سیستم هنگام بازشدن این پنجره"
                    : "رابط شبکه‌ای برای نمایش پیدا نشد.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("TrafficWatch interface listing: {0}", ex.GetType().Name);
                if (!settingsClosed) AdapterStatusText.Text = "دریافت اطلاعات رابط شبکه ممکن نشد. پایش مستقل ادامه دارد.";
            }
        }
        #region them
        private bool clicked = false;
        private Point lmAbs = new Point();
        private void Init()
        {
            this.Loaded += MainWindow_Loaded;
            this.MouseMove += PnMouseMove;
            this.MouseDown += PnMouseDown;
            this.MouseUp += PnMouseUp;
            this.MouseLeave += MainWindow_MouseLeave;
            if (this.WindowState == WindowState.Normal)
            {
                ButtonMaximized.Content = "¨";
            }
            else
            {
                ButtonMaximized.Content = "q";
            }
        }
        private void MainWindow_MouseLeave(object sender, MouseEventArgs e)
        {
            clicked = false;
        }
        private void MainWindow_Loaded(object sender,RoutedEventArgs e) => TrafficPalette.Apply(Resources);
        void PnMouseDown(object sender, System.Windows.Input.MouseEventArgs e)
        {
            clicked = true;
            this.lmAbs = e.GetPosition(this);
            this.lmAbs.Y = Convert.ToInt16(this.Top) + this.lmAbs.Y;
            this.lmAbs.X = Convert.ToInt16(this.Left) + this.lmAbs.X;
        }

        void PnMouseUp(object sender, System.Windows.Input.MouseEventArgs e)
        {
            clicked = false;
        }

        void PnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (clicked)
            {
                Point MousePosition = e.GetPosition(this);
                Point MousePositionAbs = new Point()
                {
                    X = Convert.ToInt16(this.Left) + MousePosition.X,
                    Y = Convert.ToInt16(this.Top) + MousePosition.Y
                };
                Left = this.Left + (MousePositionAbs.X - this.lmAbs.X);
                Top = this.Top + (MousePositionAbs.Y - this.lmAbs.Y);
                this.lmAbs = MousePositionAbs;
            }
        }

        private void ButtonClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }

        private void ButtonMinimized_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void ButtonMaximized_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
                ButtonMaximized.Content = "¨";
            }
            else
            {
                this.WindowState = WindowState.Maximized;
                ButtonMaximized.Content = "q";
            }
        }
        #endregion

        private void CmbInterface_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = CmbInterface.SelectedItem as InterfaceSnapshot;
            // Windows provides cumulative bytes, not speeds; never append "/s" to these values.
            lblBytesSent.Content = selected?.Sent is long sent ? Conv(sent).ToString() : "—";
            lblBytesReceived.Content = selected?.Received is long received ? Conv(received).ToString() : "—";
        }
        static readonly string[] SizeSuffixes =
                   { "bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB" };
        static string SizeSuffix(Int64 value, int decimalPlaces = 1)
        {
            if (value < 0) { return "-" + SizeSuffix(-value); }
            if (value == 0) { return "0.0 bytes"; }

            // mag is 0 for bytes, 1 for KB, 2, for MB, etc.
            int mag = (int)Math.Log(value, 1024);

            // 1L << (mag * 10) == 2 ^ (10 * mag) 
            // [i.e. the number of bytes in the unit corresponding to mag]
            decimal adjustedSize = (decimal)value / (1L << (mag * 10));

            // make adjustment when the value is large enough that
            // it would round up to 1000 or more
            if (Math.Round(adjustedSize, decimalPlaces) >= 1000)
            {
                mag += 1;
                adjustedSize /= 1024;
            }

            return string.Format("{0:n" + decimalPlaces + "} {1}",
                adjustedSize,
                SizeSuffixes[mag]);
        }
        static string SizeSuffix(Double value, int decimalPlaces = 1)
        {
            if (value < 0) { return "-" + SizeSuffix(-value); }
            if (value == 0) { return "0.0 bytes"; }

            // mag is 0 for bytes, 1 for KB, 2, for MB, etc.
            int mag = (int)Math.Log(value, 1024);

            // 1L << (mag * 10) == 2 ^ (10 * mag) 
            // [i.e. the number of bytes in the unit corresponding to mag]
            decimal adjustedSize = (decimal)value / (1L << (mag * 10));

            // make adjustment when the value is large enough that
            // it would round up to 1000 or more
            if (Math.Round(adjustedSize, decimalPlaces) >= 1000)
            {
                mag += 1;
                adjustedSize /= 1024;
            }

            return string.Format("{0:n" + decimalPlaces + "} {1}",
                adjustedSize,
                SizeSuffixes[mag]);
        }
        private string Conv(double n)
        {

            return SizeSuffix(n).ToString();
        }
        
        #region Dashboard Server Settings Event Handlers
        
        private void chkWebServerEnabled_Checked(object sender, RoutedEventArgs e)
        {
            if(loadingSettings)return;
            Properties.Settings.Default.WebServerEnabled = true;
            Properties.Settings.Default.Save();
            UpdateAccessInfo();
            LoadServerInfo();
            
            // راه‌اندازی مجدد سرور
            RestartServer();
        }
        
        private void chkWebServerEnabled_Unchecked(object sender, RoutedEventArgs e)
        {
            if(loadingSettings)return;
            Properties.Settings.Default.WebServerEnabled = false;
            Properties.Settings.Default.Save();
            UpdateAccessInfo();
            LoadServerInfo();
            
            // توقف سرور
            StopServer();
        }
        
        private void btnSavePort_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int port = int.Parse(txtPort.Text);
                if (port < 1 || port > 65535)
                {
                    MessageBox.Show("Port must be between 1 and 65535", "Invalid Port", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                Properties.Settings.Default.HttpPort = port;
                Properties.Settings.Default.Save();
                MessageBox.Show($"Port saved successfully: {port}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                UpdateAccessInfo();
                LoadServerInfo();
                
                // راه‌اندازی مجدد سرور اگر فعال است
                if (chkWebServerEnabled.IsChecked.HasValue && chkWebServerEnabled.IsChecked.Value)
                {
                    RestartServer();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Invalid port number: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void chkSecurityEnabled_Checked(object sender, RoutedEventArgs e)
        {
            if(loadingSettings)return;
            Properties.Settings.Default.SecurityEnabled = true;
            Properties.Settings.Default.Save();
            UpdateAccessInfo();
        }
        
        private void chkSecurityEnabled_Unchecked(object sender, RoutedEventArgs e)
        {
            if(loadingSettings)return;
            Properties.Settings.Default.SecurityEnabled = false;
            Properties.Settings.Default.Save();
            UpdateAccessInfo();
        }
        
        private void btnGenerateToken_Click(object sender, RoutedEventArgs e)
        {
            // تولید توکن امنیتی تصادفی
            var tokenBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
            var token = Convert.ToBase64String(tokenBytes).Replace("+", "-").Replace("/", "_").Substring(0, 32);
            
            txtSecurityToken.Text = token;
            Properties.Settings.Default.SecurityToken = token;
            Properties.Settings.Default.Save();
            MessageBox.Show("Security token generated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        
        private void btnSaveSecurity_Click(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.SecurityEnabled = chkSecurityEnabled.IsChecked ?? false;
            Properties.Settings.Default.SecurityToken = txtSecurityToken.Text;
            Properties.Settings.Default.AllowedIPs = txtAllowedIPs.Text;
            Properties.Settings.Default.Save();
            
            MessageBox.Show("Security settings saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            UpdateAccessInfo();
            LoadServerInfo();
        }
        
        /// <summary>
        /// هندلر تغییر وضعیت افزونه - بروزرسانی تب افزونه‌های فعال
        /// </summary>
        private void OnAddonStateChanged_Handler(object sender, AddonStateChangedEventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                LoadAddonsList();
                UpdateActiveAddonsTab();
            });
        }
        
        /// <summary>
        /// راه‌اندازی مجدد سرور وب
        /// </summary>
        private void RestartServer()
        {
            try
            {
                // توقف سرور قبلی
                StopServer();
                
                // ایجاد و شروع سرور جدید
                _server = App._Server = new Server();
                _server.Start();
                
                MessageBox.Show("Web dashboard server restarted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restarting server: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        /// <summary>
        /// توقف سرور وب
        /// </summary>
        private void StopServer()
        {
            try
            {
                if (_server != null)
                {
                    _server.Abort();
                    if (App._Server == _server) App._Server=null;
                    _server = null;
                }
                
                // همچنین سرور اصلی برنامه را متوقف می‌کنیم
                if (App._Server != null)
                {
                    App._Server.Abort();
                    App._Server = null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error stopping server: {ex.Message}");
            }
        }
        
        #endregion
    }
}
