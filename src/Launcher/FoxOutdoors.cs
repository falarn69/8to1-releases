using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    bool foxHasParcel;
    double outdoorFoxX = 879;
    void FoxParcel() => foxHasParcel = true;

    // Landscape.Cabin starts at (295,129). The door occupies x306..311, y117..128.
    // Keep every frame on the same three-pixel grid as the landscape.
    static BitmapSource CabinDoor(int opening)
    {
        var image = new Pixels(32,32);
        void B(int x,int y,int w,int h,uint color) => image.Rect(x+13,y+8,w,h,color);
        const uint edge=0x2d1927, gold=0xffcb65, light=0xfff3bd;
        if (opening>0)
        {
            for(int y=0;y<32;y++)
            for(int x=0;x<32;x++)
            {
                double distance=Math.Sqrt((x-15.5)*(x-15.5)+(y-9)*(y-9));
                image.TintPixel(x,y,0xffa43a,Math.Max(0,1-distance/15)*opening*.15);
            }
            for(int y=0;y<5;y++)
            for(int x=0;x<6+y*2;x++)
                image.TintPixel(13-y+x,20+y,0xffc463,(5-y)*opening*.032);
        }
        B(-1,-1,8,13,edge);
        B(0,0,6,12,0xff9f40);
        B(1,1,4,10,light);
        int width=6-opening;
        B(6-width,0,width,12,0x522635);
        B(6-width,1,width-1,10,0x995136);
        B(6-width,1,1,10,0xc9793d);
        B(6-width,5,width-1,1,0x643235);
        B(6-width,9,width-1,1,0x643235);
        B(6-width,6,1,1,light);
        if (width>=4)
        {
            B(7-width,1,width-2,4,edge);
            B(8-width,2,width-3,2,opening>0 ? light : gold);
        }
        B(-1,12,8,1,opening>0 ? gold : 0xb66139);
        B(-2,13,10,1,opening>0 ? 0xda8241u : 0x754133u);
        B(1,-4,4,3,edge);
        B(2,-4,2,2,opening>0 ? light : 0xff9c35);
        return image.Image();
    }

    static FrameworkElement OnCanvas(Canvas host,FrameworkElement visual,double x,double y)
    {
        Canvas.SetLeft(visual,x);
        Canvas.SetTop(visual,y);
        host.Children.Add(visual);
        return visual;
    }

    Action BuildDoor(FoxSave f)
    {
        var scene = new Canvas { Width=96, Height=102 };
        var frames=Enumerable.Range(0,5).Select(CabinDoor).ToArray();
        var door=Sharp(frames[0],96);
        OnCanvas(scene,door,0,0);
        var present=ItemArt(22,32);
        OnCanvas(scene,present,62,31);
        var hint=Text("Войти",16,C("FFF0C8"));
        hint.HorizontalAlignment=HorizontalAlignment.Center;
        var sign=new Border {
            Background=C("EF241928"), BorderBrush=C("C48A52"), BorderThickness=new Thickness(2),
            Width=84, Height=30, Child=hint
        };
        OnCanvas(scene,sign,6,71);
        var pointer=new Pixels(6,3);
        for(int i=0;i<3;i++)pointer.Rect(2-i,i,2+i*2,1,0xffcf80);
        var tip=Sharp(pointer.Image(),18);tip.Height=9;
        OnCanvas(scene,tip,39,63);
        var button=new Button{Width=96,Height=102,Content=scene,Style=(Style)FindResource("Pet")};
        AutomationProperties.SetName(button,"Домик");
        Place(button,879,327);
        bool entering=false,hover=false;
        int frame=0;
        (bool box,bool returned,bool away)? previous=null;
        void Paint()
        {
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool away=f.JourneyEnd>now;
            bool returned=f.JourneyEnd>0&&!away;
            bool box=f.Gifts>0||returned;
            bool hot=entering||button.IsMouseOver||button.IsKeyboardFocused;
            if(previous!=(box,returned,away)||hover!=hot)
            {
                previous=(box,returned,away);
                hover=hot;
                present.Visibility=box?Visibility.Visible:Visibility.Hidden;
                hint.Foreground=hot?C("392023"):C("FFF0C8");
                sign.Background=hot?C("FFDA8C"):C("EF241928");
                sign.BorderBrush=hot?C("FFEEBD"):C("C48A52");
                string help=returned?"Лиса вернулась из похода":box?"Лиса принесла подарок":away?"Лиса в походе":"Войти в домик";
                AutomationProperties.SetHelpText(button,help);
                button.ToolTip=box||away?help:null;
            }
            int target=entering?4:hot?3:0;
            if(target==frame)return;
            frame=AnimateWorld&&!f.ReducedMotion?frame+Math.Sign(target-frame):target;
            door.Source=frames[frame];
        }
        button.MouseEnter+=(_,_)=>Paint();
        button.MouseLeave+=(_,_)=>Paint();
        button.GotKeyboardFocus+=(_,_)=>Paint();
        button.LostKeyboardFocus+=(_,_)=>Paint();
        button.Click+=(_,_)=>{
            if(entering||popup!=null)return;
            FoxSound("door");
            if(!AnimateWorld||f.ReducedMotion){FoxHouse();return;}
            entering=true;
            Paint();
            var curtain=new Border{
                Background=new RadialGradientBrush(Color.FromRgb(255,217,152),Color.FromRgb(26,16,33)){
                    Center=new Point(927d/1152,366d/648), GradientOrigin=new Point(927d/1152,366d/648),
                    RadiusX=.21, RadiusY=.36
                }, IsHitTestVisible=false
            };
            Page.Children.Add(curtain);
            var fade=new DoubleAnimation(0,.82,TimeSpan.FromMilliseconds(250));
            fade.Completed+=(_,_)=>{
                entering=false;
                if(!Page.Children.Contains(curtain))return;
                Page.Children.Remove(curtain);
                if(popup==null)FoxHouse();
            };
            curtain.BeginAnimation(OpacityProperty,fade);
        };
        Paint();
        return Paint;
    }

    static BitmapSource GardenVisitor(string season,bool folded)
    {
        var p=new Pixels(12,12);
        if(season=="Зима")
        {
            p.Rect(5,2,2,8,0xc7e4ff);p.Rect(2,5,8,2,0xffffff);
            p.Rect(4,4,4,4,0xffffff);
        }
        else if(season=="Осень")
        {
            p.Rect(2,7,3,2,0x9e442f);
            p.Rect(4,4,folded?3:5,4,0xff953e);
            p.Rect(6,2,3,3,0xffcc5a);
            p.Rect(5,6,2,1,0xbc4d2a);
        }
        else if(season=="Лето")
        {
            p.Rect(3,4,6,5,0xa9d654);p.Rect(4,5,4,3,0xffff95);
            p.Rect(folded?4:2,2,3,2,0xf8ffce);p.Rect(folded?5:7,2,3,2,0xf8ffce);
        }
        else
        {
            int width=folded?2:4;
            p.Rect(5-width,2,width,5,0xff8c9b);p.Rect(7,2,width,5,0xff8c9b);
            p.Rect(5-width,3,width,2,0xffd5a5);p.Rect(7,3,width,2,0xffd5a5);
            p.Rect(2,7,3,2,0xcb688f);p.Rect(7,7,3,2,0xcb688f);
            p.Rect(5,4,2,5,0x452a48);
        }
        return p.Image();
    }

    static void HolidayDecoration(Canvas sky)
    {
        var today=DateTime.Today;
        var decoration=new Pixels(24,30);
        if(today is { Month: 12, Day: >= 20 } or { Month: 1, Day: <= 10 })
        {
            decoration.Rect(10,24,4,6,0x54283d);
            for(int tier=0;tier<3;tier++)
            for(int row=0;row<8;row++)
            {
                int radius=1+tier*2+row*3/4;
                int y=5+tier*6+row;
                decoration.Rect(12-radius,y,radius*2,1,0x183e3f);
                decoration.Rect(12-radius,y,radius,1,0x267461);
                if(row<4)decoration.Rect(12-radius,y,2,1,0xc0eadd);
            }
            decoration.Rect(11,0,2,6,0xffd26e);
            decoration.Rect(9,2,6,2,0xffef9d);
            foreach(var (x,y) in new[]{(10,9),(14,13),(8,16),(13,19),(5,23),(17,22)})
                decoration.Rect(x,y,2,2,x%2==0?0xff7954u:0xffe26du);
        }
        else if(today is {Month:10,Day:>=24})
        {
            decoration.Rect(12,13,3,7,0x603432);
            decoration.Rect(5,17,14,13,0xc9582d);
            decoration.Rect(3,19,18,9,0xe88232);
            decoration.Rect(9,17,5,13,0xffa442);
            decoration.Rect(6,21,3,3,0x44293a);
            decoration.Rect(15,21,3,3,0x44293a);
            decoration.Rect(8,26,8,2,0xffed91);
        }
        else return;
        var art=Sharp(decoration.Image(),72);art.Height=90;
        OnCanvas(sky,art,1062,438);
    }

    void PlaceOutdoorFox(Canvas sky)
    {
        var f=cfg.Fox;
        HolidayDecoration(sky);
        var paintDoor=BuildDoor(f);
        var image=Sharp(Camp.Fox(true,f.Coat,f.Hat,extraWear:f.ExtraWear),120);
        var pet=new Button{
            Content=image,Width=120,Height=120,Style=(Style)FindResource("Pet"),
            ToolTip=f.Name+"   /   Погладить • ПКМ — уход"
        };
        AutomationProperties.SetName(pet,"Погладить лису");
        Place(pet,879,438);
        var heart=OnCanvas(sky,Mark("heart",C("FF6859")),914,440);
        var nap=OnCanvas(sky,Text("z Z",16,Brushes.White),920,448);
        var parcel=OnCanvas(sky,ItemArt(22,32),860,480);
        var peek=Sharp((BitmapSource)image.Source,40);
        peek.Clip=new RectangleGeometry(new Rect(1,5,21,18));
        OnCanvas(sky,peek,962,346);
        var arrow=new Pixels(10,12);
        for(int y=0;y<8;y++)
        {
            arrow.Rect(1,y,y+1,1,0x261d35);
            if(y>1&&y<7)arrow.Rect(2,y,y-1,1,0xfff9d4);
        }
        arrow.Rect(4,7,3,3,0x261d35);arrow.Rect(5,7,1,2,0xfff9d4);
        var toy=OnCanvas(sky,Sharp(arrow.Image(),20),0,0);
        var question=OnCanvas(sky,Text("?",24,C("FFDA8A")),920,440);
        var visitors=new[]{GardenVisitor(Season,false),GardenVisitor(Season,true)};
        var visitor=Sharp(visitors[0],24);
        OnCanvas(sky,visitor,842,467);
        var tracks=new Queue<FrameworkElement>();
        var print=new Pixels(5,4);
        print.Rect(0,0,1,1,0x7d91b5);print.Rect(2,0,1,1,0x7d91b5);
        print.Rect(4,0,1,1,0x7d91b5);print.Rect(1,2,3,2,0x7d91b5);
        var paw=print.Image();
        double x=879,lastTrack=x;
        outdoorFoxX=x;
        bool right=false,asleep=false,returning=false;
        long stretchStart=-1000,parcelUntil=0,noticedAt=0;
        string? lastNotice=null;
        var mirror=new ScaleTransform(-1,1);
        image.RenderTransformOrigin=new Point(.5,.5);
        var frames=new Dictionary<(bool,int,int,bool,int,int,int),BitmapSource>();
        var outfit=(f.Coat,f.Hat,f.ExtraWear);
        (bool,int,int,bool,int,int,int)? last=null;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
        bool rain=cfg.Weather is "Дождь" or "Гроза";
        bool snow=Season=="Зима"||cfg.Weather=="Снег";
        void Draw()
        {
            bool animated=AnimateWorld&&!f.ReducedMotion&&IsActive&&popup==null;
            int interval=animated?40:250;
            if(timer.Interval.TotalMilliseconds!=interval)timer.Interval=TimeSpan.FromMilliseconds(interval);
            if(WindowState==WindowState.Minimized)return;
            paintDoor();
            if(outfit!=(f.Coat,f.Hat,f.ExtraWear))
            {
                outfit=(f.Coat,f.Hat,f.ExtraWear);
                frames.Clear();
                last=null;
                peek.Source=Camp.Fox(true,f.Coat,f.Hat,extraWear:f.ExtraWear);
            }
            long now=Environment.TickCount64;
            bool away=f.JourneyEnd>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool happy=now<foxHappy;
            long idle=now-foxActive;
            bool awake=happy||idle<25000;
            if(!awake&&!asleep&&!away)FoxSlept();
            if(awake&&asleep)stretchStart=now;
            asleep=!awake;
            if(foxHasParcel){parcelUntil=now+6500;foxHasParcel=false;}
            if(latestNotice?.Title!=lastNotice){lastNotice=latestNotice?.Title;noticedAt=now;}
            bool error=latestNotice?.Error==true&&now-noticedAt<5000;
            bool delivery=now<parcelUntil||latestNotice is { Task:not null, Error:false }&&now-noticedAt<5000;
            // A short outing interrupts idle time only. Pointer movement and petting take priority.
            bool hiding=animated&&rain&&idle>=8000&&idle<14500;
            bool playing=animated&&awake&&!happy&&!rain&&idle>3000&&idle<7800;
            bool wandering=animated&&!happy&&awake&&!rain&&idle>9000&&idle<16500;
            bool peeking=animated&&!happy&&f.Trust>=20&&idle is >19000 and <21700;
            bool trick=animated&&f.Trust>=60&&happy&&foxHappy-now<1000;
            if(wandering&&idle>13200) returning=true;
            if(returning&&!wandering)
            {
                returning=false;
                if(!away&&animated&&FoxSeasonGift())parcelUntil=now+6000;
            }
            bool visible=!away&&!hiding;
            peek.Opacity=!away&&hiding?1:0;
            toy.Opacity=visible&&trick?1:0;
            pet.Visibility=visible?Visibility.Visible:Visibility.Hidden;
            heart.Opacity=visible&&happy?1:0;
            nap.Opacity=visible&&!awake?1:0;
            parcel.Opacity=visible&&delivery&&!happy&&!error?1:0;
            question.Opacity=visible&&error&&!happy?1:0;
            visitor.Opacity=visible&&playing?1:0;
            if(!visible)return;

            var cursor=Mouse.GetPosition(Page);
            double goal=Math.Clamp(cursor.X-60,cfg.Compact?570:718,1026);
            if(!awake||idle>16500)goal=Phase=="Ночь"?858:879;
            if(rain&&idle is >6000 and <14500)goal=914;
            if(wandering)goal=idle<12900?1146:879;
            if(peeking)goal=cfg.Compact?504:668;
            if(playing)
            {
                double target=905+93*Math.Sin(idle*.002);
                Canvas.SetLeft(visitor,target);
                Canvas.SetTop(visitor,456+13*Math.Sin(idle*.005));
                visitor.Source=visitors[(int)(now/130%2)];
                goal=target-54;
            }
            double distance=goal-x;
            bool walking=animated&&!pet.IsMouseOver&&!happy&&Math.Abs(distance)>12;
            if(walking)
            {
                right=distance>0;
                x+=Math.Clamp(distance,-6,6);
                outdoorFoxX=x;
                image.RenderTransform=right?mirror:Transform.Identity;
                if(snow&&Math.Abs(x-lastTrack)>=27)
                {
                    if(tracks.Count==8)sky.Children.Remove(tracks.Dequeue());
                    var footprint=Sharp(paw,10);footprint.Height=8;
                    tracks.Enqueue(OnCanvas(sky,footprint,lastTrack+55,525+(int)(x/27)%2*4));
                    footprint.BeginAnimation(OpacityProperty,new DoubleAnimation(.8,0,TimeSpan.FromSeconds(4)));
                    lastTrack=x;
                }
            }
            if(peeking&&!walking){right=true;image.RenderTransform=mirror;}
            double lift=walking?(now/100%2==0?3:6):0;
            if(playing&&idle is >5350 and <6050)
            {
                double phase=(idle-5350)/700d;
                lift+=Math.Round(4*phase*(1-phase)*(f.Trust>=20?43:31));
            }
            if(playing&&snow&&idle is >6050 and <6850)
                lift-=Math.Round(24*Math.Sin((idle-6050)*Math.PI/800));
            image.Clip=lift<0?new RectangleGeometry(new Rect(0,0,120,91+lift)):null;
            var margin=new Thickness(x,438-lift,0,0);
            if(pet.Margin!=margin)pet.Margin=margin;
            double head=x+(right?77:29);
            Canvas.SetLeft(toy,x+(right?86:10));Canvas.SetTop(toy,494-lift);
            Canvas.SetLeft(heart,head);Canvas.SetLeft(nap,head);
            Canvas.SetLeft(parcel,x+(right?94:-8));Canvas.SetLeft(question,head);
            if(happy)Canvas.SetTop(heart,430+(animated?Math.Sin(now/180d)*5:0));
            var point=Mouse.GetPosition(pet);
            int look=(point.X<44?-1:point.X>76?1:0)*(right?-1:1);
            int wag=animated&&awake?(int)Math.Round(Math.Sin(now/(happy?110d:380d))*(happy?3:2)):0;
            bool blink=awake&&animated&&now%4300<180;
            int step=walking?(int)(now/100%4):-1;
            int stretch=animated&&now-stretchStart<800?(int)Math.Round(2*Math.Sin((now-stretchStart)*Math.PI/800)):0;
            int ears=animated&&awake&&now%3500<250?(now/3500%2==0?1:-1):0;
            var key=(awake,look,wag,blink,step,stretch,ears);
            if(last==key)return;
            last=key;
            if(!frames.TryGetValue(key,out var frame))
            {
                if(frames.Count>=128)frames.Clear();
                frames[key]=frame=Camp.Fox(awake,f.Coat,f.Hat,look,wag,blink,step,f.ExtraWear,stretch,ears);
            }
            image.Source=frame;
        }
        pet.Click+=(_,_)=>{
            foxActive=Environment.TickCount64;
            foxHappy=foxActive+1500;
            FoxPet();
            Draw();
        };
        pet.MouseRightButtonUp+=(_,e)=>{e.Handled=true;FoxCare();};
        timer.Tick+=(_,_)=>Draw();
        pet.Loaded+=(_,_)=>{Draw();timer.Start();};
        pet.Unloaded+=(_,_)=>timer.Stop();
    }
}
