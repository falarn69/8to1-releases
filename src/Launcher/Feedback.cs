using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    Action? refreshIndicator;
    (string Title,string Detail,bool Error,Job? Task)? latestNotice;
    DispatcherTimer? noticeTimer;

    void Transition(UIElement element,double distance)
    {
        if(cfg.Lite)return;
        var motion=new TranslateTransform();
        element.RenderTransform=motion;
        var ease=new QuadraticEase{EasingMode=EasingMode.EaseOut};
        var duration=TimeSpan.FromMilliseconds(165);
        motion.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(distance,0,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        element.BeginAnimation(OpacityProperty,new DoubleAnimation(.68,1,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
    }
    void Notify(string title,string detail,bool error=false,Job? task=null)
    {
        latestNotice=(title,detail,error,task);
        noticeTimer?.Stop();
        if(!error)
        {
            noticeTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
            noticeTimer.Tick+=(sender,_)=>{
                ((DispatcherTimer)sender!).Stop();
                if(sender==noticeTimer){latestNotice=null;Chrome();}
            };
            noticeTimer.Start();
        }
        Chrome();
    }
    void Indicator()
    {
        refreshIndicator=null;
        if(current==5 && latestNotice==null)return;
        var job=current==5?null:activeJob;
        var note=latestNotice;
        if(current==5 && note?.Task!=null)return;
        if(job==null && note==null)return;
        bool home=current==0;
        var width = home ? (cfg.Compact ? 350 : Busy ? 214 : 264) : 350;
        var fg=home?Brushes.White:ink;
        var color=job!=null?accent:note?.Error==true?(Light&&!home?C("A02A35"):C("FF9786")):home?C("96EAC4"):Good;
        var title=Text("",15,fg);
        var line=Line(Mark(job!=null?"get":note?.Error==true?"exit":"check",color,1),Gap(title,10));
        title.MaxWidth=width-50;
        var meter=new Border{Background=color,HorizontalAlignment=HorizontalAlignment.Left,Height=3,VerticalAlignment=VerticalAlignment.Bottom};
        var grid = new Grid { Width = width, MinHeight = 42 };
        if (job == null && note is {} notice)
        {
            title.Text = notice.Title;
            title.TextWrapping = TextWrapping.Wrap;
            title.MaxHeight = 44;
        }
        grid.Children.Add(Gap(line, 12, 5, 8, 5));
        grid.Children.Add(meter);
        var button=ButtonFor(grid,()=>{
            if(job!=null){Go(5);return;}
            if(note is not {} saved)return;
            latestNotice=null;noticeTimer?.Stop();Chrome();
            if(saved.Task!=null)JobDetail(saved.Task);
            else Notice(saved.Title,saved.Detail,()=>{});
        },"Статус загрузки",home?C("EC151C32"):surface);
        button.Padding=new Thickness(0);
        button.HorizontalAlignment=HorizontalAlignment.Left;
        button.VerticalAlignment=VerticalAlignment.Center;
        Bar.Children.Add(Gap(button, home ? (cfg.Compact ? 218 : 372) : 496));
        if(job!=null)
        {
            refreshIndicator=()=>{
                title.Text=(job.Percent<0?"Загрузка":$"{job.Percent:0}%")+"   "+job.Name;
                meter.Width=job.Percent<0?width*.18:width*job.Percent/100;
                button.ToolTip=job.Name+"\n"+job.Detail+"\nВ очереди "+pending.Count+"   ·   Открыть загрузки";
            };
            refreshIndicator();
        }
        else if(note is {} n)
        {

            button.ToolTip=n.Title+"\n"+n.Detail+"\nНажми для подробностей";
            meter.Width=width;
            Transition(button,-5);
        }
    }

    void UpdateAfterWork()
    {
        if(popup!=null || operation!=null){Chrome();return;}
        if(route.PageId==9)
        {
            var p=cfg.Packs.FirstOrDefault(x=>x.Id==route.Id);
            if(p==null)Go(3);else Manage(p);
        }
        else if(route.PageId is 0 or 3 or 5)Go(route.PageId);
        else if(route.PageId is 2 or 6){Chrome();refreshCatalog?.Invoke();}
        else Chrome();
    }
}
