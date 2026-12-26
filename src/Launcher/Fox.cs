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
    public const int Count=20;
    int[] finds=new int[Count];
    public int[] Finds {
        get=>finds;
        set{
            finds=new int[Count];
            if(value!=null)Array.Copy(value,finds,Math.Min(Count,value.Length));
        }
    }
    public static int HatId(int i)=>i is >=4 and <=6?i-3:i is >=16 and <Count?i-12:0;
    public static int Slot(int i)=>i<4?i+2:i-1;
    public bool Earn(long seconds){
        if(seconds<=0)return false;
        Time+=seconds;
        int n=(int)(Time/1800);Time%=1800;Gifts+=n;return n>0;
    }
    public int Open(){
        if(Gifts<1)return -1;
        Gifts--;
        var pool=Enumerable.Range(0,Count).ToArray();
        var fresh=pool.Where(i=>Finds[i]==0).ToArray();
        if(fresh.Length>0)pool=fresh;
        int prize=pool[Random.Shared.Next(pool.Length)];Finds[prize]++;
        if(HatId(prize)>0)Hat=HatId(prize);else Room|=1<<Slot(prize);
        return prize;
    }
}

public partial class MainWindow
{
    long foxActive=Environment.TickCount64,foxHappy;
    static readonly string[] coats=["Рыжая","Снежная","Ночная","Золотая"];
    static readonly string[] things=["Цветок","Гирлянда","Книги","Кристалл","Шапка","Шарф","Корона","Кактус","Часы","Зелье","Свечи","Карта","Сундук","Гриб","Радио","Луна","Венок","Очки","Колпак","Наушники"];
    void PlaceFox(Canvas sky){
        var f=cfg.Fox;
        var image=Sharp(Camp.Fox(true,f.Coat,f.Hat),120);
        var pet=new Button{Content=image,Width=120,Height=120,Style=(Style)FindResource("Pet"),ToolTip="Погладить • "+f.Name};
        AutomationProperties.SetName(pet,"Погладить лису");Place(pet,879,438);
        var heart=Mark("heart",C("FF6859"));Canvas.SetLeft(heart,920);Canvas.SetTop(heart,445);sky.Children.Add(heart);
        var sleep=Text("z Z",16,Brushes.White);Canvas.SetLeft(sleep,905);Canvas.SetTop(sleep,448);sky.Children.Add(sleep);
        bool shown=f.Gifts>0;
        var house=ButtonFor(Line(),FoxHouse,"Домик",panel);
        house.Width=150;house.Height=52;house.Padding=new Thickness(4);
        void HouseLabel(){
            house.Content=Line(ItemArt(shown?22:23,30),Gap(Text(shown?"Подарок":"Домик",16,shown?onAccent:ink),9));
            house.Background=shown?accent:panel;
            house.ToolTip=shown?"Открыть подарок • "+f.Gifts:f.Name+" • "+f.Finds.Count(n=>n>0)+" / "+FoxSave.Count;
        }
        HouseLabel();
        Place(house,974,392);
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

            if(shown!=(f.Gifts>0)){shown=f.Gifts>0;HouseLabel();}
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
        // Window curtains, sill and joinery.
        foreach(int x in new[]{30,76}){
            B(x,8,6,30,0x52293b);B(x+1,8,4,29,0xa13d43);B(x+2,8,1,28,0xd66a48);
            B(x,26,6,2,0xf5b55e);
        }
        B(28,7,56,1,0x321f2e);B(28,8,56,1,0xffb863);
        B(30,42,52,2,0x4a2a35);
        for(int x=38;x<76;x+=7){
            int h=x%5+3;
            for(int i=0;i<h;i++){int w=i/2;B(x-w,39-h+i,w*2+1,1,0x1e233e);}
        }
        B(11,35,18,1,0xea985a);B(11,36,18,2,0x402333);
        B(82,39,20,1,0xffb96b);B(82,40,20,2,0x492736);
        if(Has(0))foreach(int x in new[]{24,84})for(int y=59;y<69;y+=2)B(x,y,3,1,0xf8de96);
        (int x,int y)[] anchors=[(0,41),(84,10),(28,48),(70,47),(10,3),(4,57),(97,53),(79,59),(58,24)];
        for(int i=7;i<=15;i++)if(Has(FoxSave.Slot(i))){
            var (x,y)=anchors[i-7];PaintItem(p,i,x,y);
        }
        var scene=Sharp(p.Image(),448);scene.Height=304;return scene;
    }
    static Image ItemArt(int id,int size=48){
        var p=new Pixels(16,16);PaintItem(p,id,0,0);
        var img=Sharp(p.Image(),size);img.Height=size;return img;
    }
    static void PaintItem(Pixels p,int id,int x,int y){
        const uint dark=0x291e34,gold=0xffbc53,sun=0xffed9b,cream=0xffefd4,wood=0x9e503d,oak=0xd98148,
            red=0xe4514c,pink=0xff899d,sea=0x39bdb7,ice=0x95ffea,blue=0x395188,green=0x4c9850,lime=0xabe370,purple=0x9056bb;
        void R(int a,int b,int w,int h,uint c)=>p.Rect(x+a,y+b,w,h,c);
        void Boxed(int a,int b,int w,int h,uint c){R(a,b,w,h,dark);R(a+1,b+1,w-2,h-2,c);}
        void Pot(){Boxed(4,10,8,6,wood);R(4,10,8,2,oak);R(6,12,1,2,gold);}
        void Star(int u,int v,uint c){R(u-1,v,3,1,c);R(u,v-1,1,3,c);}
        switch(id){
            case 0: Pot();R(7,5,2,6,green);R(4,7,4,2,lime);R(5,2,6,4,pink);R(6,1,4,6,red);R(7,3,2,2,sun);break;
            case 1:for(int u=0;u<16;u++)R(u,3+Math.Min(u,15-u)/2,1,2,wood);
                for(int u=1;u<15;u+=4)R(u,4+Math.Min(u,15-u)/2,3,4,u==1?red:u==5?ice:u==9?gold:pink);break;
            case 2:for(int i=0;i<3;i++){int u=1+i*5;Boxed(u,2+i%2,5,12-i%2,i==0?red:i==1?sea:purple);R(u+1,5,3,1,sun);R(u+1,11,3,1,gold);}break;
            case 3:for(int u=-5;u<=5;u++){int h=7-Math.Abs(u);R(8+u,8-h,1,2*h,u<0?ice:u<3?sea:blue);}Star(5,5,cream);break;
            case 4:Boxed(2,7,12,6,red);R(4,5,8,4,red);R(6,2,4,3,cream);R(2,11,12,3,cream);break;
            case 5:Boxed(1,3,14,6,sea);R(8,7,5,8,sea);R(2,5,12,1,ice);R(8,11,5,2,ice);break;
            case 6:R(2,7,12,6,gold);for(int u=2;u<14;u+=5)R(u,3,2,6,sun);R(7,8,2,3,sea);R(2,12,12,1,wood);break;
            case 7:Pot();R(6,1,4,10,green);R(7,2,1,8,lime);R(3,4,2,4,green);R(4,7,3,2,green);R(10,6,3,2,green);R(12,3,2,5,lime);R(6,0,3,2,pink);break;
            case 8:Boxed(6,9,4,6,wood);R(6,12,4,2,gold);Boxed(2,1,12,10,oak);R(4,3,8,6,sun);R(7,3,1,4,dark);R(8,6,3,1,dark);R(5,1,6,1,gold);break;
            case 9:Boxed(5,2,6,7,ice);Boxed(3,7,10,8,ice);R(4,9,8,5,purple);R(5,9,2,3,pink);R(5,1,6,3,oak);Star(12,4,cream);break;
            case 10:for(int i=0;i<3;i++){int a=2+i*5,b=7-i%2*4;R(a,b+2,3,13-b,gold);R(a,b+2,2,12-b,cream);R(a,b-1,3,3,0xff842d);R(a+1,b-2,1,4,sun);}break;
            case 11:Boxed(2,1,12,14,wood);R(3,2,10,11,0xf5c689);R(4,4,5,4,green);R(8,7,4,5,sea);R(4,9,2,2,red);R(1,1,14,1,gold);R(1,14,14,1,oak);break;
            case 12:Boxed(0,4,16,11,wood);R(1,5,14,3,oak);R(2,5,12,1,gold);R(1,9,14,1,dark);R(6,8,4,4,dark);R(7,8,2,3,sun);break;
            case 13:Boxed(5,7,6,8,cream);R(3,4,10,5,red);R(5,2,6,4,red);R(1,6,14,3,red);R(4,5,2,2,cream);R(9,3,2,2,cream);R(10,7,2,2,cream);break;
            case 14:for(int i=0;i<5;i++)R(9+i,5-i,1,2,cream);Boxed(1,5,14,10,oak);Boxed(3,7,6,6,blue);R(5,9,2,2,dark);R(10,7,3,2,ice);R(10,11,2,2,dark);break;
            case 15:R(4,2,3,10,gold);R(3,4,2,6,sun);R(5,10,5,3,gold);R(7,12,5,1,sun);R(6,1,3,2,sun);R(11,10,2,2,sun);Star(11,5,cream);break;
            case 16:R(1,7,14,4,green);for(int i=2;i<15;i+=4){Star(i,i%3+5,pink);R(i,i%3+5,1,1,sun);}break;
            case 17:R(0,5,16,2,dark);foreach(int i in new[]{1,9}){Boxed(i,5,6,6,blue);R(i+1,6,2,1,ice);}break;
            case 18:R(1,11,14,2,purple);for(int i=0;i<5;i++)R(3+i,9-i*2,10-i*2,2,purple);R(3,9,10,2,gold);Star(11,3,sun);break;
            case 19:Boxed(2,2,12,10,blue);R(4,4,8,9,0x293147);foreach(int i in new[]{1,11})Boxed(i,7,5,7,sea);break;
            case 20:R(1,5,14,7,red);R(3,6,10,5,gold);R(4,7,8,3,wood);break;
            case 21:R(7,0,2,5,wood);Boxed(3,4,10,11,gold);R(6,6,4,7,sun);break;
            case 22:Boxed(2,6,12,9,red);R(1,5,14,3,pink);R(7,4,2,10,gold);R(4,2,3,3,sun);R(9,2,3,3,sun);break;
            case 23:Boxed(2,7,12,8,oak);for(int i=0;i<6;i++)R(1+i,7-i,14-i*2,2,red);R(6,10,4,5,dark);R(3,9,2,3,sun);break;
        }
    }
    void FoxHouse(){
        TrackTime();
        var f=cfg.Fox;
        var d=Dialog("Домик лисы",1060);
        var left=new StackPanel{Width=448};
        var right=new StackPanel{Width=528};
        d.Children.Add(Line(left,Gap(right,24)));
        var name=Text(f.Name,22,accent);name.Width=298;
        left.Children.Add(Line(name,ActionButton("Имя лисы",()=>{
            var edit=Dialog("Как зовут лису?",560);
            var field=Field(f.Name,"Имя лисы");field.MaxLength=14;
            edit.Children.Add(field);
            edit.Children.Add(Gap(Line(ActionButton("Сохранить",()=>{
                if(field.Text.Trim().Length==0)return;
                f.Name=field.Text.Trim();Save();FoxHouse();
            },true),Gap(ActionButton("Назад",FoxHouse),8)),0,14));
            field.Focus();field.SelectAll();
        })));
        var scene=new Grid{Width=448,Height=304,ClipToBounds=true};
        left.Children.Add(Gap(scene,0,10));
        var timerLabel=Text("",16,ink);timerLabel.Width=295;
        var time=Text("",16,accent);
        left.Children.Add(Gap(Line(ItemArt(22,32),Gap(timerLabel,8),time),0,13));
        var bar=new Border{Background=accent,HorizontalAlignment=HorizontalAlignment.Left};
        left.Children.Add(Gap(new Border{Height=8,Background=surface,Child=bar},0,6));
        var tabs=Line();right.Children.Add(tabs);
        var heading=Text("",16,muted);right.Children.Add(Gap(heading,0,14));
        var shelf=new StackPanel{Height=270};right.Children.Add(Gap(shelf,0,10));
        var nav=Line();right.Children.Add(Gap(nav,0,7));
        var note=Text("",16,accent);note.Width=465;note.TextTrimming=TextTrimming.CharacterEllipsis;
        var giftSlot=Line();
        d.Children.Add(Gap(Line(note,giftSlot),0,18));
        int tab=f.Gifts>0?2:0,page=0,lastGifts=f.Gifts;
        string message="";
        var pet=Sharp(Camp.Fox(true,f.Coat,f.Hat),160);
        pet.Margin=new Thickness(0,108,0,0);
        int[] decor=[20,21,0,1,2,3,7,8,9,10,11,12,13,14,15];
        int[] wear=[4,5,6,16,17,18,19];
        int[] all=Enumerable.Range(0,FoxSave.Count).ToArray();
        int Bit(int i)=>1<<(i>=20?i-20:FoxSave.Slot(i));
        bool Owned(int i)=>i>=20||f.Finds[i]>0;
        bool On(int i)=>FoxSave.HatId(i)>0?f.Hat==FoxSave.HatId(i):(f.Room&Bit(i))!=0;
        void Clock(){
            long elapsed=session==null?0:Math.Max(0,watch.ElapsedMilliseconds/1000-counted);
            if(f.Time+elapsed>=1800){TrackTime();elapsed=0;}
            double progress=Math.Clamp(f.Time+elapsed,0,1800);
            var remain=TimeSpan.FromSeconds(1800-progress);
            timerLabel.Text="До подарка в игре";
            time.Text=$"{remain.Minutes:00}:{remain.Seconds:00}";
            bar.Width=448*progress/1800;
            if(lastGifts!=f.Gifts){lastGifts=f.Gifts;Draw();}
        }
        void Toggle(int id){
            if(!Owned(id)){message="Найди предмет в подарке за игру";note.Text=message;return;}
            if(FoxSave.HatId(id)>0)f.Hat=On(id)?0:FoxSave.HatId(id);
            else f.Room^=Bit(id);
            message=On(id)?"Добавлено в домик":"Убрано в коллекцию";
            Save();Draw();
        }
        void OpenGift(){
            if(f.Gifts<1)return;
            var id=f.Open();lastGifts=f.Gifts;
            message=(f.Finds[id]==1?"Новая находка   /   ":"Получено   /   ")+things[id];
            tab=2;page=id/9;Save();Sound(true);Draw();Clock();
        }
        void Draw(){
            scene.Children.Clear();scene.Children.Add(Den(f));
            pet.Source=Camp.Fox(true,f.Coat,f.Hat);scene.Children.Add(pet);
            tabs.Children.Clear();shelf.Children.Clear();nav.Children.Clear();giftSlot.Children.Clear();
            string[] labels=["Облик","Интерьер","Находки"];
            for(int j=0;j<3;j++){
                int k=j;
                var b=ActionButton(labels[k],()=>{tab=k;page=0;message="";Draw();},tab==k);
                b.Width=170;tabs.Children.Add(Gap(b,0,0,8));
            }
            int[] items=tab==0?wear:tab==1?decor:all;
            int per=tab==0?6:9;
            int pages=(items.Length+per-1)/per;
            int obtained=f.Finds.Count(n=>n>0);
            heading.Text=tab switch{0=>"Выбери цвет и аксессуар",1=>"Нажми, чтобы поставить или убрать предмет",_=>$"Собрано   {obtained} / {FoxSave.Count}     •     Подарок раз в 30 мин"};
            if(tab==0){
                var row=Line();shelf.Children.Add(row);
                for(int j=0;j<coats.Length;j++){
                    int k=j;
                    var pick=ButtonFor(Sharp(Camp.Fox(true,k),72),()=>{f.Coat=k;message="Окрас   /   "+coats[k];Save();Draw();},coats[j],f.Coat==j?accent:surface);
                    pick.Width=125;pick.Height=84;pick.Padding=new Thickness(0);pick.ToolTip=coats[j];row.Children.Add(Gap(pick,0,0,8));
                }
            }
            StackPanel? line=null;
            int pos=0;
            foreach(int i in items.Skip(page*per).Take(per)){
                if(pos++%3==0){line=Line();shelf.Children.Add(Gap(line,0,tab==0?8:pos==1?0:8));}
                bool owned=Owned(i),chosen=owned&&On(i);
                string label=i>=20?(i==20?"Ковёр":"Фонарь"):things[i];
                var text=new StackPanel{Width=108};
                var icon=ItemArt(i,48);icon.Opacity=owned?1:.45;
                text.Children.Add(Text(label,16,chosen?onAccent:owned?ink:muted));
                string caption=!owned?"Закрыто":chosen?(FoxSave.HatId(i)>0?"Надето":"В домике"):i<20&&f.Finds[i]>1?"× "+f.Finds[i]:FoxSave.HatId(i)>0?"Надеть":"Поставить";
                text.Children.Add(Gap(Text(caption,14,chosen?onAccent:muted),0,6));
                var tile=ButtonFor(Line(icon,Gap(text,4)),()=>Toggle(i),label,chosen?accent:surface);
                tile.Height=82;tile.Width=170;tile.Padding=new Thickness(1);
                tile.ToolTip=owned?chosen?"Убрать":caption:"Откроется в подарке за игру";
                line!.Children.Add(Gap(tile,0,0,8));
            }
            var prev=ActionButton("Назад",()=>{page--;Draw();});prev.IsEnabled=page>0;
            var next=ActionButton("Дальше",()=>{page++;Draw();});next.IsEnabled=page<pages-1;
            nav.Children.Add(prev);nav.Children.Add(Gap(Text((page+1)+" / "+pages,16,muted),16,0,16));nav.Children.Add(next);
            if(tab==0&&f.Hat!=0)nav.Children.Add(Gap(ActionButton("Снять",()=>{f.Hat=0;Save();Draw();}),12));
            note.Text=message!=""?message:obtained==FoxSave.Count?"Коллекция собрана!":"Уже найдено   "+obtained+" из "+FoxSave.Count+"   •   Без повторов";
            var gift=ActionButton(f.Gifts>0?"Открыть подарок   "+f.Gifts:"Подарков пока нет",OpenGift,f.Gifts>0);
            gift.IsEnabled=f.Gifts>0;gift.Width=306;
            var done=ActionButton("Готово",()=>Go(0),f.Gifts==0);done.Width=158;
            giftSlot.Children.Add(Gap(gift,55));giftSlot.Children.Add(Gap(done,12));
        }
        Draw();Clock();
        var ticker=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
        int frame=0;
        ticker.Tick+=(_,_)=>{
            if(++frame%4==0)Clock();
            if(AnimateWorld)pet.Source=Camp.Fox(true,f.Coat,f.Hat,0,(int)Math.Round(Math.Sin(frame*.5)*2),frame%16==0);
        };
        d.Loaded+=(_,_)=>ticker.Start();d.Unloaded+=(_,_)=>ticker.Stop();
    }
}
