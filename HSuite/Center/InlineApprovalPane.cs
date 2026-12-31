using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
namespace H.Center;

// A single immutable request; no automatic approval or default trust.
internal sealed class InlineApprovalPane : Border
{
    internal sealed record Decision(bool Approved,bool Remember);
    internal static readonly Decision Denied=new(false,false);
    readonly TextBlock heading=new(){FontSize=17,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock details=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock comparison=new(){FlowDirection=FlowDirection.LeftToRight,TextAlignment=TextAlignment.Center,HorizontalAlignment=HorizontalAlignment.Stretch,FontSize=24,FontWeight=FontWeights.SemiBold,Foreground=CenterChrome.Text,Margin=new Thickness(0,7,0,7),Visibility=Visibility.Collapsed};
    internal TextBlock ComparisonMark=>comparison;
    readonly TextBox preview=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MinHeight=55,MaxHeight=120,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Visibility=Visibility.Collapsed};
    readonly CheckBox remember=new(){Content=new TextBlock{Text="اعتماد به همین گوشی در اتصال‌های بعدی (اختیاری)",TextWrapping=TextWrapping.Wrap,Foreground=CenterChrome.Text},IsChecked=false,Visibility=Visibility.Collapsed,Foreground=CenterChrome.Text,Margin=new Thickness(0,5,0,5)};
    readonly WrapPanel actions=new();
    readonly TextBlock remaining=new(){Foreground=CenterChrome.Muted,Margin=new Thickness(0,5,0,0)};
    internal Button DenyButton {get;private set;}=new();
    internal Button AllowButton {get;private set;}=new();
    TaskCompletionSource<Decision>? pending;
    internal bool Pending=>pending!=null;
    internal CheckBox RememberToggle=>remember;
    internal InlineApprovalPane()
    {
        Padding=new Thickness(12);Margin=new Thickness(0,6,0,8);CornerRadius=new CornerRadius(12);
        Background=CenterChrome.Surface;BorderBrush=CenterChrome.Rim;BorderThickness=new Thickness(1);
        Visibility=Visibility.Collapsed;
        var column=new StackPanel();
        column.Children.Add(heading);
        column.Children.Add(new ScrollViewer{Content=details,MaxHeight=120,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        column.Children.Add(comparison);column.Children.Add(preview);column.Children.Add(remember);column.Children.Add(remaining);column.Children.Add(actions);Child=column;
    }
    internal async Task<Decision> AskAsync(string title,string message,CancellationToken life,CancellationToken caller=default,
        bool canRemember=false,string? fullText=null,string acceptText="تأیید",TimeSpan? duration=null,string? comparisonMark=null)
    {
        Dispatcher.VerifyAccess();
        if(pending!=null||life.IsCancellationRequested||caller.IsCancellationRequested)return Denied;
        var mine=new TaskCompletionSource<Decision>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending=mine;heading.Text=title;details.Text=message;preview.Text=fullText??"";
        preview.Visibility=fullText==null?Visibility.Collapsed:Visibility.Visible;
        comparison.Text=comparisonMark??"";comparison.Visibility=comparisonMark==null?Visibility.Collapsed:Visibility.Visible;
        remember.IsChecked=false;remember.Visibility=canRemember?Visibility.Visible:Visibility.Collapsed;
        DenyButton=new Button{Content="رد درخواست",MinWidth=110,Margin=new Thickness(3)};
        AllowButton=new Button{Content=acceptText,MinWidth=110,Margin=new Thickness(3)};
        actions.Children.Clear();actions.Children.Add(DenyButton);actions.Children.Add(AllowButton);
        DenyButton.Click+=(_,_)=>{if(ReferenceEquals(pending,mine))Resolve(Denied);};
        AllowButton.Click+=(_,_)=>{if(ReferenceEquals(pending,mine))Resolve(new(true,remember.Visibility==Visibility.Visible&&remember.IsChecked==true));};
        Visibility=Visibility.Visible;DenyButton.Focus();
        using var expiry=CancellationTokenSource.CreateLinkedTokenSource(life,caller);
        var span=duration??TimeSpan.FromSeconds(90);expiry.CancelAfter(span);long deadline=Environment.TickCount64+(long)span.TotalMilliseconds;
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        void UpdateRemaining()=>remaining.Text="مهلت پاسخ: "+Math.Max(0,(deadline-Environment.TickCount64+999)/1000)+" ثانیه";
        timer.Tick+=(_,_)=>UpdateRemaining();UpdateRemaining();timer.Start();
        using var registration=expiry.Token.Register(()=>{if(!Dispatcher.HasShutdownStarted)_=Dispatcher.InvokeAsync(()=>{if(ReferenceEquals(pending,mine))Resolve(Denied);});});
        try{var decision=await mine.Task.ConfigureAwait(false);return expiry.IsCancellationRequested?Denied:decision;}
        finally{
            void Cleanup(){
                timer.Stop();
                if(ReferenceEquals(pending,mine)){pending=null;Visibility=Visibility.Collapsed;details.Text="";preview.Text="";comparison.Text="";comparison.Visibility=Visibility.Collapsed;remember.IsChecked=false;actions.Children.Clear();}
            }
            if(Dispatcher.CheckAccess())Cleanup();else if(!Dispatcher.HasShutdownStarted)await Dispatcher.InvokeAsync(Cleanup).Task.ConfigureAwait(false);
        }
    }
    internal void Cancel(){Dispatcher.VerifyAccess();Resolve(Denied);}
    void Resolve(Decision result){DenyButton.IsEnabled=false;AllowButton.IsEnabled=false;pending?.TrySetResult(result);}
}