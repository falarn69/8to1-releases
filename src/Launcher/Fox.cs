using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace LauncherLab;

public sealed class FoxSave
{
    public string Name {get;set;}="Искра";
    public int Coat {get;set;}
    public int Hat {get;set;}
    public int Room {get;set;}=3;
    public long Time {get;set;}
    public int Gifts {get;set;}
    public int[] Finds {get;set;}=new int[7];
    public bool Earn(long seconds){
        if(seconds<=0)return false;
        Time+=seconds;
        int n=(int)(Time/1800);Time%=1800;Gifts+=n;return n>0;
    }
    public int Open(){
        if(Gifts<1)return -1;
        Gifts--;
        var pool=new[]{0,0,0,1,1,1,2,2,3,3,4,4,5,6};
        var fresh=pool.Where(i=>Finds[i]==0).ToArray();
        if(fresh.Length>0)pool=fresh;
        int prize=pool[Random.Shared.Next(pool.Length)];Finds[prize]++;
        if(prize<4)Room|=1<<(prize+2);else Hat=prize-3;
        return prize;
    }
}

public partial class MainWindow
{
    long foxActive=Environment.TickCount64,foxHappy;
    static readonly string[] coats=["Рыжая","Снежная","Ночная","Золотая"];
    static readonly string[] things=["Цветок","Гирлянда","Книги","Кристалл","Шапка","Шарф","Корона"];
    void PlaceFox(Canvas sky){
        var f=cfg.Fox;
        var image=Sharp(Camp.Fox(true,f.Coat,f.Hat),120);
        var pet=new Button{Content=image,Width=120,Height=120,Style=(Style)FindResource("Pet"),ToolTip="Погладить • "+f.Name};
        AutomationProperties.SetName(pet,"Погладить лису");Place(pet,879,438);
        var heart=Mark("heart",C("FF6859"));Canvas.SetLeft(heart,920);Canvas.SetTop(heart,445);sky.Children.Add(heart);
        var sleep=Text("z Z",16,Brushes.White);Canvas.SetLeft(sleep,905);Canvas.SetTop(sleep,448);sky.Children.Add(sleep);
        bool shown=f.Gifts>0;
        var house=ActionButton(shown?"Подарок":"Домик",FoxHouse,shown);
        Place(house,1008,397);
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
                (bool,int,int,bool,int,int,int)? last=null;
        double x=879;
        bool right=false;
        var frames=new Dictionary<(bool,int,int,bool,int,int,int),System.Windows.Media.Imaging.BitmapSource>();
        var mirror=new ScaleTransform(-1,1);
        image.RenderTransformOrigin=new Point(.5,.5);
        void Draw(){
            long now=Environment.TickCount64;
            bool happy=now<foxHappy,awake=happy||now-foxActive<25000;
            double goal=awake?Math.Clamp(System.Windows.Input.Mouse.GetPosition(Page).X-60,cfg.Compact?570:718,1026):879;
            double distance=goal-x;
            bool walking=IsActive&&popup==null&&!pet.IsMouseOver&&!house.IsMouseOver&&Math.Abs(distance)>12&&!happy&&!running;
            if(walking){
                right=distance>0;x+=Math.Clamp(distance,-6,6);
                image.RenderTransform=right?mirror:Transform.Identity;
                pet.Margin=new Thickness(x,438-(now/100%2==0?3:6),0,0);
            }else if(pet.Margin.Top!=438)pet.Margin=new Thickness(x,438,0,0);
            Canvas.SetLeft(heart,x+(right?62:36));Canvas.SetLeft(sleep,x+35);
            var point=System.Windows.Input.Mouse.GetPosition(pet);
            int look=(point.X<44?-1:point.X>76?1:0)*(right?-1:1);
            int wag=AnimateWorld&&awake?(int)Math.Round(Math.Sin(now/(happy?110d:380d))*(happy?3:2)):0;
            bool blink=awake&&AnimateWorld&&now%4300<180;
            heart.Opacity=happy?1:0;sleep.Opacity=awake?0:1;
            if(happy)Canvas.SetTop(heart,430+(AnimateWorld?Math.Sin(now/180d)*5:0));

            if(shown!=(f.Gifts>0)){shown=f.Gifts>0;house.Content=Text(shown?"Подарок":"Домик",16,shown?onAccent:ink);house.Background=shown?accent:surface;}
            int step=walking?(int)(now/100%4):-1;
            var key=(awake,look,wag,blink,f.Coat,f.Hat,step);
            if(last==key)return;
            last=key;
            if(!frames.TryGetValue(key,out var frame))frames[key]=frame=Camp.Fox(awake,f.Coat,f.Hat,look,wag,blink,step);
            image.Source=frame;
        }
        pet.Click+=(_,_)=>{foxActive=Environment.TickCount64;foxHappy=foxActive+1500;Sound(true);Draw();};
        timer.Tick+=(_,_)=>Draw();
        pet.Loaded+=(_,_)=>{Draw();timer.Start();};
        pet.Unloaded+=(_,_)=>timer.Stop();
    }
    static Image Den(FoxSave f){
        var p=new Pixels(112,76);
        void B(int x,int y,int w,int h,uint c)=>p.Rect(x,y,w,h,c);
        bool Has(int i)=>(f.Room&(1<<i))!=0;
        B(0,0,112,76,0x382334);
        for(int i=0;i<8;i++){B(0,i*7,112,6,i%2==0?0x754141u:0x693940u);B(0,i*7,112,1,0x905043);B(i*31%100,i*7,1,6,0x482937);}
        for(int y=56;y<76;y+=5){B(0,y,112,4,0x9a5845);B(0,y,112,1,0xbd7252);for(int x=y*3%24;x<112;x+=24)B(x,y,1,4,0x693940);}
        B(0,50,112,6,0x442b36);B(0,50,112,1,0xae6447);
        foreach(int x in new[]{3,103}){B(x,0,6,56,0x482636);B(x,0,1,56,0xac5b40);}
        B(33,8,46,34,0x39263a);B(36,11,40,28,0x253259);B(36,26,40,13,0x775589);
        for(int i=0;i<16;i++)B(37+i*17%38,12+i*11%14,1,1,0xffedb5);
        B(62,14,7,7,0xffe6aa);B(65,13,5,6,0x253259);
        for(int x=36;x<76;x++){int h=3+Math.Abs(x%16-8);B(x,39-h,1,h,0x363556);}
        B(55,10,2,30,0x472839);B(35,24,42,2,0x472839);B(31,40,50,2,0xe59960);
        if(Has(0)){B(20,59,72,10,0x713342);B(23,58,66,12,0xcf634b);B(25,60,62,8,0xffbb67);B(27,61,58,6,0xac4843);}
        if(Has(1)){B(18,0,1,20,0x231e33);B(13,17,11,15,0x352537);B(15,19,7,10,0xfe942b);B(16,21,5,7,0xffdc64);B(17,22,3,5,0xfff9ab);}
        if(Has(2)){B(18,42,2,10,0x5ba34a);B(14,45,5,3,0x90bc53);B(16,39,6,6,0xff7284);B(18,41,2,2,0xffdc62);B(14,50,10,7,0xca6741);B(13,49,12,2,0xff9960);}
        if(Has(3))for(int x=10;x<103;x++){int y=2+(int)(4*Math.Abs(Math.Sin(x*.07)));B(x,y,1,1,0x211c31);if(x%8==0)B(x,y+1,2,3,x%16==0?0xffdc72u:0x58dacbu);}
        if(Has(4)){B(82,39,20,2,0xe39862);for(int i=0;i<5;i++)B(83+i*4,29+i%3,3,10-i%3,i%2==0?0xb54b48u:0x50aca3u);}
        if(Has(5)){for(int i=-5;i<=5;i++){int h=8-Math.Abs(i);B(91+i,49-h,1,2*h,i<0?0x96fffau:0x4ab6e1u);}B(85,57,13,2,0x342643);}
        var scene=Sharp(p.Image(),448);scene.Height=304;return scene;
    }
    void FoxHouse(){
        TrackTime();
        var f=cfg.Fox;
        var d=Dialog("Домик лисы",1000);
        var left=new StackPanel{Width=448};var right=new StackPanel{Width=466};
        d.Children.Add(Line(left,Gap(right,24)));
        var scene=new Grid{Width=448,Height=304};
        left.Children.Add(scene);
        var name=Field(f.Name,"Имя лисы");name.MaxLength=14;name.Width=255;
        left.Children.Add(Gap(Line(name,Gap(ActionButton("Сохранить имя",()=>{
            if(string.IsNullOrWhiteSpace(name.Text))return;
            f.Name=name.Text.Trim();Save();Notify("Имя сохранено",f.Name);
        }),8)),0,12));
        string[] tabs=["Облик","Домик","Находки"];
        int mode=f.Gifts>0?2:0;
        string note="";
        var foot=Text("",16,muted);foot.Width=790;
        int previous=f.Gifts;
        void Draw(){
            scene.Children.Clear();scene.Children.Add(Den(f));
            var pet=Sharp(Camp.Fox(true,f.Coat,f.Hat),160);
            pet.Margin=new Thickness(0,108,0,0);scene.Children.Add(pet);
            right.Children.Clear();
            var bar=Line();right.Children.Add(bar);
            for(int j=0;j<3;j++){int i=j;bar.Children.Add(Gap(ActionButton(tabs[i],()=>{mode=i;note="";Draw();},mode==i),0,0,6));}
            void Option(string label,bool active,Action change){
                var b=ActionButton(label,()=>{change();Save();Draw();},active);b.Width=218;
                if(right.Children.Count==0||right.Children[^1] is not StackPanel row||row.Children.Count>=2){row=Line();right.Children.Add(Gap(row,0,6));}
                row.Children.Add(Gap(b,0,0,8));
            }
            if(mode==0){
                right.Children.Add(Gap(Text("Цвет шерсти"),0,16));
                for(int j=0;j<4;j++){int i=j;Option(coats[i],f.Coat==i,()=>f.Coat=i);}
                right.Children.Add(Gap(Text("Аксессуары"),0,14));
                Option("Без украшений",f.Hat==0,()=>f.Hat=0);
                for(int j=4;j<7;j++){int i=j;if(f.Finds[i]>0)Option(things[i],f.Hat==i-3,()=>f.Hat=i-3);}
                right.Children.Add(Gap(Explain("Шапку, шарф и корону лиса приносит в подарок за время в игре."),0,12));
            }else if(mode==1){
                right.Children.Add(Gap(Explain("Нажми на предмет, чтобы поставить или убрать его."),0,18));
                string[] decor=["Ковёр","Фонарь",..things.Take(4)];
                for(int j=0;j<6;j++){int i=j;if(i<2||f.Finds[i-2]>0)Option(decor[i],(f.Room&(1<<i))!=0,()=>f.Room^=1<<i);}
                right.Children.Add(Gap(Explain("Новые украшения появятся в подарках."),0,18));
            }else{
                right.Children.Add(Gap(Text("Коллекция   "+f.Finds.Count(x=>x>0)+" / 7",24),0,12));
                for(int i=0;i<7;i++){
                    var t=Text(things[i],16,f.Finds[i]>0?ink:muted);t.Width=185;
                    var rarity=Text(i<3?"Обычный":i<5?"Редкий":"Эпический",16,i<3?muted:i<5?accent:ink);rarity.Width=166;
                    right.Children.Add(Gap(Line(t,rarity,Text("× "+f.Finds[i])),0,6));
                }
                if(f.Gifts>0)right.Children.Add(Gap(ActionButton("Открыть подарок   "+f.Gifts,()=>{
                    note="Получено   "+things[f.Open()];Save();Sound(true);Draw();Clock();
                },true),0,10));
                right.Children.Add(Gap(Explain(note==""?"До полной коллекции подарки не повторяются.":note,accent),0,8));
            }
        }
        Draw();
        void Clock(){
            long elapsed=session==null?0:Math.Max(0,watch.ElapsedMilliseconds/1000-counted);
            if(f.Time+elapsed>=1800){TrackTime();elapsed=0;}
            var remaining=TimeSpan.FromSeconds(Math.Max(0,1800-f.Time-elapsed));
            foot.Text=$"До подарка   {remaining.Minutes:00}:{remaining.Seconds:00} в игре     /     Подарков   {f.Gifts}";
            if(previous!=f.Gifts){if(previous<f.Gifts){mode=2;note="Новый подарок!";Draw();}previous=f.Gifts;}
        }
        Clock();
        var ticker=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        ticker.Tick+=(_,_)=>Clock();
        d.Loaded+=(_,_)=>ticker.Start();d.Unloaded+=(_,_)=>ticker.Stop();
        d.Children.Add(Gap(Line(foot,ActionButton("Готово",()=>Go(0),true)),0,18));
    }
}