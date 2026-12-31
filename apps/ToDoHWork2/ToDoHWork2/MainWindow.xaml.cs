using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
namespace ToDoHWork2
{
    public partial class MainWindow : Window
    {
        public static MainWindow? Me { get; private set; }
        private readonly Database? _database;
        private readonly WorkBook _book;
        internal Database Database => _database ?? throw new InvalidOperationException("No database in layout fixture");
        public MainWindow() : this(null) { }
        internal MainWindow(WorkBook? fixture)
        {
            _database = fixture == null ? new Database() : null;
            _book = fixture ?? Database.Data;
            InitializeComponent();
            LayoutHeader(Width);
            SizeChanged += (_,e)=>LayoutHeader(e.NewSize.Width);
            H.UI.Glass.Attach(this,true);
            Title = "H Suite  •  " + Title;
            WorkList.SelectionChanged += (_, e) => { if(e.Source == WorkList) RefreshTaskbar(); };
            var glyph = new DrawingImage(new GeometryDrawing(Brushes.White, new Pen(Brushes.Black, .8), Geometry.Parse("M9,2 H15 V9 H22 V15 H15 V22 H9 V15 H2 V9 H9 Z")));
            glyph.Freeze();
            var add = new ThumbButtonInfo { Description="فهرست جدید", ImageSource=glyph, DismissWhenClicked=true };
            add.Click += (_, _) => Add_Click(this,new RoutedEventArgs());
            TaskbarItemInfo = new TaskbarItemInfo();
            TaskbarItemInfo.ThumbButtonInfos.Add(add);
            if(fixture == null)
            {
                Me = this;
                Closing += (_, _) => Database.Save();
                var publisher = new CompanionStatus.Publisher("todo", () => WorkList.Items.Count);
                Closed += (_, _) => { publisher.Dispose(); Me = null; };
            }
            foreach (var tasks in _book.Works) AddWorkBook(new Page { Tasks = tasks });
            RefreshTaskbar();
        }
        internal void LayoutHeader(double width)
        {
            bool narrow=width<560;
            HeaderIcon.Width=HeaderIcon.Height=narrow?30:38;
            HeaderIcon.Margin=new Thickness(0,0,narrow?5:10,0);
            HeaderTitle.FontSize=narrow?17:20;
            HeaderSubtitle.Visibility=narrow?Visibility.Collapsed:Visibility.Visible;
            ImportCalendarButton.Padding=NewListButton.Padding=narrow?new Thickness(7,6,7,6):new Thickness(12,7,12,7);
            ImportCalendarButton.FontSize=NewListButton.FontSize=narrow?12:13;
        }
        private void AddWorkBook(Page page)
        {
            var tabItem = new TabItem { Header=CreateHeader(page.Tasks), Content=page, Tag=page };
            page.ProgressChanged += (_, _) => RefreshTaskbar();
            WorkList.Items.Add(tabItem);
            WorkList.SelectedItem = tabItem;
        }
        private StackPanel CreateHeader(Tasks tasks)
        {
            var panel = new StackPanel { MaxWidth=165, MinWidth=86 };
            var title = new TextBlock { Text=tasks.Title, FontSize=13, FontWeight=FontWeights.SemiBold, TextTrimming=TextTrimming.CharacterEllipsis, ToolTip=tasks.Title };
            var date = new TextBlock { Text=tasks.Date.ToString("yyyy-MM-dd HH:mm"), FontSize=10, FlowDirection=FlowDirection.LeftToRight, TextAlignment=TextAlignment.Right };
            var headerForeground = new System.Windows.Data.Binding("Foreground"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(TabItem),1)};
            title.SetBinding(TextBlock.ForegroundProperty, headerForeground);
            date.SetBinding(TextBlock.ForegroundProperty, headerForeground);
            panel.Children.Add(title); panel.Children.Add(date);
            return panel;
        }
        internal void RefreshTaskbar()
        {
            if(TaskbarItemInfo == null) return;
            if(WorkList.SelectedItem is TabItem { Content: Page page } && page.Tasks.Items.Count > 0)
            {
                TaskbarItemInfo.ProgressValue = page.CompletedFraction;
                TaskbarItemInfo.ProgressState = TaskbarItemProgressState.Normal;
                TaskbarItemInfo.Description = "پیشرفت فهرست: " + page.Tasks.Title;
            }
            else
            {
                TaskbarItemInfo.ProgressState = TaskbarItemProgressState.None;
                TaskbarItemInfo.Description = "مدیریت کارها";
            }
        }
        internal void Remove(TabItem tabItem)
        {
            WorkList.Items.Remove(tabItem);
            if(tabItem.Content is Page page) _book.Works.Remove(page.Tasks);
            RefreshTaskbar();
        }
        private void CalendarImport_Click(object sender, RoutedEventArgs e)
        {
            if (_database == null) return;
            var picker = new Microsoft.Win32.OpenFileDialog{Filter="بسته رویداد H Suite (*.hcalendar.json)|*.hcalendar.json",CheckFileExists=true};
            if (picker.ShowDialog(this)!=true) return;
            H.Core.CalendarTaskTransfer transfer;
            try { transfer=H.Core.CalendarTaskTransfer.Read(picker.FileName); }
            catch(Exception) { MessageBox.Show(this,"فایل رویداد معتبر نیست.","تقویم");return; }
            if(CalendarImport.AlreadyImported(_book,transfer.EventId)){MessageBox.Show(this,"این رویداد قبلاً وارد شده است.","تقویم");return;}
            var pc=new System.Globalization.PersianCalendar();
            var date=$"{pc.GetYear(transfer.Date)}/{pc.GetMonth(transfer.Date):00}/{pc.GetDayOfMonth(transfer.Date):00}";
            if(MessageBox.Show(this,transfer.Title+"\n"+date+"\nبه فهرست رویدادهای تقویم اضافه شود؟","ورود رویداد تقویم",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            var inbox=CalendarImport.Add(_book,transfer);
            if(inbox==null)return;
            try { Database.SaveChecked(); }
            catch(Exception)
            {
                inbox.Items.RemoveAll(x=>x.CalendarEventId==transfer.EventId.ToString("D"));
                if(inbox.Items.Count==0)_book.Works.Remove(inbox);
                MessageBox.Show(this,"رویداد ذخیره نشد.","تقویم");return;
            }
            TabItem? existing=null;
            foreach(var obj in WorkList.Items)
                if(obj is TabItem tab && tab.Content is Page page && ReferenceEquals(page.Tasks,inbox)){existing=tab;break;}
            if(existing!=null)WorkList.Items.Remove(existing);
            AddWorkBook(new Page{Tasks=inbox});
            MessageBox.Show(this,"رویداد تقویم با موفقیت وارد شد.","تقویم");
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("نام فهرست جدید را وارد کنید:") { Owner=this };
            if(dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
                AddNewWork(dialog.Result);
        }
        internal void AddNewWork(string title)
        {
            if(!string.IsNullOrWhiteSpace(title)) AddWorkBook(new Page { Tasks=_book.Add(title.Trim()) });
        }
    }
}
