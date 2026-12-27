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
        var house=ButtonFor(Line(),FoxHouse,"Домик");
        if(cfg.Carved)house.Style=(Style)FindResource("Pet");house.Width=176;house.Height=62;
        void HouseLabel(){
            if(!cfg.Carved){
                house.Background=shown?accent:surface;
                house.Content=Line(ItemArt(shown?22:23,40),Gap(Text(shown?"Подарок":"Домик",16,shown?onAccent:ink),10));
                house.ToolTip=shown?"Открыть подарок • "+f.Gifts:f.Name;
                return;
            }
            bool hot=house.IsMouseOver||house.IsKeyboardFocused;
            var board=new Pixels(88,31);
                        uint stain=cfg.Theme switch{0=>0x286657,1=>0x194331,2=>0x21507a,3=>0x603329,_=>0x283958};
            void B(int x,int y,int w,int h,uint color)=>board.Rect(x,y,w,h,color is 0x814037 or 0x522d37 or 0x69343b or 0x733945 or 0xa35b3c?Pixels.Mix(color,stain,.68):color);
            B(2,5,84,26,0x151427);B(0,7,88,22,0x151427);
            B(2,7,84,21,0x643037);B(3,6,82,20,hot?0xa35b3cu:0x814037u);
            B(3,6,82,1,0xf5b16a);B(5,8,78,17,0x3e2230);B(6,9,76,15,hot?0x733945u:0x522d37u);
            for(int j=0;j<7;j++)B(8+j*10,10+j%3*6,7,1,0x69343b);
            foreach(int x in new[]{3,83})foreach(int y in new[]{8,23}){B(x,y,2,2,0xdf904e);B(x,y,1,1,0xffeba9);}
            if(Season=="Зима"){B(3,4,82,2,0xa59bbc);B(5,3,33,2,0xffebe1);B(12,2,15,2,0xffebe1);B(65,3,17,2,0xf7dfd9);
            B(29,4,2,3,0xe3ccdd);B(73,4,3,3,0xe3ccdd);}
            var art=new Pixels(16,16);PaintItem(art,shown?22:23,0,0);
            var grid=new Grid{Width=176,Height=62};
            grid.Children.Add(Sharp(board.Image(),176));
            var icon=Sharp(art.Image(),48);icon.HorizontalAlignment=HorizontalAlignment.Left;icon.Margin=new Thickness(10,0,0,0);grid.Children.Add(icon);
            var label=Text(shown?"Подарок":"Домик",16,C(hot?"FFF6AC":"FFF1CC"));
            label.HorizontalAlignment=HorizontalAlignment.Center;label.VerticalAlignment=VerticalAlignment.Center;
            label.Margin=new Thickness(44,4,0,0);grid.Children.Add(label);
            house.Content=grid;
            house.ToolTip=shown?"Открыть подарок • "+f.Gifts:f.Name+" • "+f.Finds.Count(n=>n>0)+" / "+FoxSave.Count;
        }
        house.MouseEnter+=(_,_)=>HouseLabel();house.MouseLeave+=(_,_)=>HouseLabel();
        house.GotKeyboardFocus+=(_,_)=>HouseLabel();house.LostKeyboardFocus+=(_,_)=>HouseLabel();
        HouseLabel();
        Place(house,950,400);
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
        var p=new Pixels(224,152);
        void B(int x,int y,int w,int h,uint c)=>p.Rect(x,y,w,h,c);
        bool Has(int i)=>(f.Room&(1<<i))!=0;
        const uint black=0x20182c, shadow=0x382134,edge=0xcc7650;
        var rng=new Random(371);
        B(0,0,224,152,black);
        // Recessed planks with amber light falling away from the lantern.
        for(int y=3;y<151;y+=10){
            bool floor=y>=103;
            for(int x=2;x<222;x++){
                var light=Has(1)?Math.Max(0,1-Math.Sqrt((x-47)*(x-47)+(y-51)*(y-51))/80):0;
                uint baseColor=Pixels.Mix(floor?0x753e3du:0x49283au,0xe68c47,light*.84);
                B(x,y,1,9,baseColor);B(x,y,1,1,Pixels.Mix(baseColor,0xffbb75,floor?.38:.19));
                B(x,y+8,1,1,Pixels.Mix(baseColor,black,.33));
            }
            for(int i=0;i<17;i++)B(rng.Next(3,207),y+rng.Next(2,8),rng.Next(2,15),1,0x542c36);
            for(int x=y*3%51;x<221;x+=51)B(x,y,1,9,shadow);
        }
        foreach(int x in new[]{3,57,155,210}){
            B(x,0,11,107,black);B(x+2,0,7,106,0x6f3735);B(x+3,0,2,106,0xa4563b);
            for(int y=9;y<107;y+=83){B(x,y,11,7,0x322239);B(x+1,y+1,9,2,0x655064);B(x+4,y+2,2,2,0xe09860);}
        }
        // Alpine twilight behind the casement.
        B(63,11,98,78,black);
        for(int y=0;y<64;y++)B(67,16+y,90,1,Pixels.Mix(0x161e4d,0xc17caf,y/64d));
        for(int x=67;x<157;x++){
            int t=(int)(25+8*Math.Cos(x*.105)+3*Math.Sin(x*.24));
            for(int y=0;y<17;y++)B(x,t+y,1,1,Pixels.Mix(0x494785,0x4dd7c7,Math.Sin(y*.185)*(.48+.25*Math.Sin(x*.32))));
        }
        for(int i=0;i<35;i++)B(rng.Next(68,156),rng.Next(17,54),1,1,0xffe6c6);
        for(int x=67;x<157;x++){
            int y=(int)(44+Math.Abs(x%41-20)*.87);
            B(x,y,1,80-y,0x514b80);B(x,y,1,2+(x%41>20?4:0),0xb9a3d8);
        }
        for(int x=70;x<156;x+=7){
            int h=rng.Next(13,31);
            for(int i=0;i<h;i++){int w=Math.Max(0,i/4-i%5/2);B(x-w,80-h+i,w*2+1,1,0x182444);}
        }
        B(110,14,4,67,shadow);B(110,16,1,64,edge);
        B(66,46,92,3,shadow);B(67,48,90,1,edge);
        foreach(int x in new[]{62,148}){
            for(int y=13;y<77;y++){
                int w=7+Math.Abs(57-y)/5;
                int a=x==62?x:162-w;
                B(a,y,w,1,0x55233c);B(a+2,y,w-4,1,0xa43845);B(a+3,y,2,1,0xdb5843);
                if(y>=55&&y<59)B(a-1,y,w+2,1,0xffbb5c);
            }
        }
        void Shelf(int x,int y,int w){
            B(x,y,w,6,black);B(x+1,y,w-2,3,0xad583e);B(x+1,y,w-2,1,0xffbf74);
            foreach(int a in new[]{x+4,x+w-9})B(a,y+5,5,4,shadow);
        }
        Shelf(57,80,110);Shelf(12,75,46);Shelf(166,74,45);
        B(0,0,224,8,shadow);B(2,6,220,1,edge);
        for(int i=0;i<4;i++){B(10+i*2,8,47,2,0x321f30);B(167-i*2,8,46,2,0x321f30);}
        if(Has(0)){
            B(38,118,148,21,shadow);B(42,115,140,26,0x732f46);B(45,117,134,22,0xe79b57);
            B(47,119,130,18,0xb03d42);B(52,121,120,14,0x882c43);
            for(int x=46;x<180;x+=6){B(x,141,3,3,0xf5bd77);B(x,113,3,2,0xf5bd77);}
            foreach(int x in new[]{57,166})for(int y=-5;y<=5;y++)B(x-5+Math.Abs(y),128+y,11-2*Math.Abs(y),1,0xffb05f);
        }
        B(79,125,66,5,0x452236);B(86,130,53,2,0x5f2836);
        void Item(int id,int x,int y,int scale=2){
            var sprite=new Pixels(16,16);PaintItem(sprite,id,0,0);
            sprite.Stamp(p,x,y,scale);
        }
        if(Has(1)){B(44,0,2,29,black);for(int y=5;y<28;y+=6)B(43,y,4,3,0xc0804a);Item(21,29,21);}
        if(Has(2))Item(0,29,59,1);
        if(Has(3))for(int x=10;x<212;x++){
            int y=5+(int)(11*Math.Abs(Math.Sin((x-10)*Math.PI/101)));
            B(x,y,1,2,black);
            if(x%13==0){B(x-1,y+2,4,5,x%2==0?0xff9949u:0x41bdb2u);B(x,y+2,2,3,0xfff4af);}
        }
        if(Has(4))Item(2,170,45);
        if(Has(5)){Shelf(168,109,38);Item(3,171,78);}
        if(Has(FoxSave.Slot(7)))Item(7,12,59,1);
        if(Has(FoxSave.Slot(8)))Item(8,171,11);
        if(Has(FoxSave.Slot(9)))Item(9,53,94);
        if(Has(FoxSave.Slot(10)))Item(10,142,95);
        if(Has(FoxSave.Slot(11)))Item(11,12,21,1);
        if(Has(FoxSave.Slot(12)))Item(12,10,101,3);
        if(Has(FoxSave.Slot(13)))Item(13,202,101,1);
        if(Has(FoxSave.Slot(14)))Item(14,178,116);
        if(Has(FoxSave.Slot(15)))Item(15,120,23,1);
        if(Has(1))p.Glow(45,40,40,0xffad39,.45);
        if(Has(5))p.Glow(187,92,27,0x528aff,.27);
        if(Has(FoxSave.Slot(10)))p.Glow(157,106,23,0xff9842,.38);
        foreach(int y in new[]{0,150})B(0,y,224,2,black);
        B(0,0,2,152,black);B(222,0,2,152,black);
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
        void Sprite(params string[] rows){
            const string symbols="xamsbtivwchyr";
            uint[] palette=[dark,0x33326a,0x4c54b7,0x698cff,0x35ccf2,0x76ffff,0xeaffff,0xa365ed,0x713b38,0xc96a39,0xffab4c,0xffeb87,0xfff0e2];
            for(int j=0;j<rows.Length;j++)for(int k=0;k<rows[j].Length;k++){
                int v=symbols.IndexOf(rows[j][k]);if(v>=0)R(k,j,1,1,palette[v]);
            }
        }
        switch(id){
            case 0: Pot();R(7,5,2,6,green);R(4,7,4,2,lime);R(5,2,6,4,pink);R(6,1,4,6,red);R(7,3,2,2,sun);break;
            case 1:for(int u=0;u<16;u++)R(u,3+Math.Min(u,15-u)/2,1,2,wood);
                for(int u=1;u<15;u+=4)R(u,4+Math.Min(u,15-u)/2,3,4,u==1?red:u==5?ice:u==9?gold:pink);break;
            case 2:for(int i=0;i<3;i++){int u=1+i*5;Boxed(u,2+i%2,5,12-i%2,i==0?red:i==1?sea:purple);R(u+1,5,3,1,sun);R(u+1,11,3,1,gold);}break;
            case 3:Sprite(
".......xx.......",
"......xtbx...i..",
".....xitbsx.iti.",
"..i..xitbsx..i..",
".iti.xitbsx.....",
"..i..xttbmx.xx..",
".xxx.xbtbmxxtbx.",
".xitxxtbsmxibmx.",
".xtbsxtbsmxbsmx.",
"..xbsxbsamxsma..",
"..xsmxssamxma...",
"...xsmmaaamx....",
"..xxammvvaaxx...",
".xavvmmammvvax..",
"..xaaaaaaaaxx...",
"...xxxxxxxxx....");break;
            case 4:Boxed(2,7,12,6,red);R(4,5,8,4,red);R(6,2,4,3,cream);R(2,11,12,3,cream);break;
            case 5:Boxed(7,6,7,10,sea);Boxed(1,2,14,7,sea);R(2,3,12,1,ice);R(2,6,12,2,0x21818b);R(8,11,5,2,ice);for(int i=8;i<14;i+=2)R(i,14,1,2,sea);break;
            case 6:Boxed(1,6,14,8,oak);R(2,7,12,4,gold);for(int u=2;u<14;u+=5){R(u-1,3,4,5,dark);R(u,3,2,6,gold);R(u,3,2,2,sun);}R(6,7,4,4,wood);R(7,7,2,3,sea);R(7,7,1,1,ice);R(2,12,12,1,sun);break;
            case 7:Pot();R(6,1,4,10,green);R(7,2,1,8,lime);R(3,4,2,4,green);R(4,7,3,2,green);R(10,6,3,2,green);R(12,3,2,5,lime);R(6,0,3,2,pink);break;
            case 8:Boxed(6,9,4,6,wood);R(6,12,4,2,gold);Boxed(2,1,12,10,oak);R(4,3,8,6,sun);R(7,3,1,4,dark);R(8,6,3,1,dark);R(5,1,6,1,gold);break;
            case 9:Boxed(5,1,6,7,ice);R(6,1,4,3,oak);Boxed(3,7,10,7,ice);Boxed(2,8,12,5,0x6a8dd8);R(4,13,8,2,dark);R(4,9,8,4,0x8033c8);R(4,9,8,1,pink);R(5,7,2,4,cream);R(9,11,2,1,0xc580ff);Star(12,4,sun);break;
            case 10:for(int i=0;i<3;i++){int a=2+i*5,b=7-i%2*4;R(a,b+2,3,13-b,gold);R(a,b+2,2,12-b,cream);R(a,b-1,3,3,0xff842d);R(a+1,b-2,1,4,sun);}break;
            case 11:Boxed(2,1,12,14,wood);R(3,2,10,11,0xf5c689);R(4,4,5,4,green);R(8,7,4,5,sea);R(4,9,2,2,red);R(1,1,14,1,gold);R(1,14,14,1,oak);break;
            case 12:Boxed(0,4,16,11,wood);R(1,5,14,3,oak);R(2,5,12,1,gold);R(1,9,14,1,dark);R(6,8,4,4,dark);R(7,8,2,3,sun);break;
            case 13:Boxed(5,7,6,8,cream);R(3,4,10,5,red);R(5,2,6,4,red);R(1,6,14,3,red);R(4,5,2,2,cream);R(9,3,2,2,cream);R(10,7,2,2,cream);break;
            case 14:for(int i=0;i<5;i++)R(9+i,5-i,1,2,cream);Boxed(1,5,14,10,oak);Boxed(3,7,6,6,blue);R(5,9,2,2,dark);R(10,7,3,2,ice);R(10,11,2,2,dark);break;
            case 15:R(4,2,3,10,gold);R(3,4,2,6,sun);R(5,10,5,3,gold);R(7,12,5,1,sun);R(6,1,3,2,sun);R(11,10,2,2,sun);Star(11,5,cream);break;
            case 16:R(1,7,14,4,green);for(int i=2;i<15;i+=4){Star(i,i%3+5,pink);R(i,i%3+5,1,1,sun);}break;
            case 17:R(0,5,16,2,dark);foreach(int i in new[]{1,9}){Boxed(i,5,6,6,blue);R(i+1,6,4,2,sea);R(i+1,6,2,1,ice);R(i+3,8,1,1,ice);R(i,5,6,1,gold);}break;
            case 18:R(1,11,14,2,purple);for(int i=0;i<5;i++)R(3+i,9-i*2,10-i*2,2,purple);R(3,9,10,2,gold);Star(11,3,sun);break;
            case 19:Boxed(2,1,12,11,0x8296ce);R(4,4,8,7,0x293147);R(5,2,6,1,ice);R(2,5,2,3,blue);R(12,5,2,3,blue);foreach(int i in new[]{0,10}){Boxed(i,7,6,8,blue);R(i+1,8,3,5,sea);R(i+1,8,2,2,ice);R(i+2,13,3,1,0x17768b);}break;
            case 20:for(int u=1;u<16;u+=2)R(u,4,1,9,cream);Boxed(0,5,16,7,red);R(2,6,12,5,gold);R(3,7,10,3,wood);Star(8,8,sun);break;
            case 21:R(7,0,2,4,dark);Boxed(5,2,6,4,oak);Boxed(3,4,10,10,gold);R(2,5,12,2,dark);R(5,7,6,5,0xff842e);R(6,7,4,5,sun);R(7,8,2,4,cream);R(3,12,10,2,wood);R(5,14,6,1,dark);R(4,4,6,1,gold);break;
            case 22:Boxed(1,6,14,9,0x9e2841);R(2,8,11,5,red);Boxed(0,4,16,5,red);R(1,5,13,1,pink);R(6,5,4,9,gold);R(7,5,1,9,sun);Boxed(2,0,5,5,gold);Boxed(9,0,5,5,gold);R(6,2,4,3,gold);R(4,2,1,1,wood);R(11,2,1,1,wood);break;
            case 23:Sprite(
"..........xxx...",
".......xx.xcx...",
"......xrrxxwx...",
".....xriirxwx...",
"....xrrwwrrxx...",
"...xrrchhcwrrx..",
"..xrrcwhhwcwrrx.",
".xrrcwwwwwwcwrrx",
".xxwxccccccxwxx.",
"..xcwhhhwwwwcx..",
"..xwwhyhxhhxwx..",
"..xcwhhhxwwxcx..",
"..xwwwwwxwhxwx..",
"..xcccccxwwxcx..",
".xrrrrrrrrrrrrx.",
".xxxxxxxxxxxxxx.");break;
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
        var shelf=new StackPanel{Height=326};right.Children.Add(Gap(shelf,0,10));

        var note=Text("",16,accent);note.Width=465;note.TextTrimming=TextTrimming.CharacterEllipsis;
        var giftSlot=Line();
        d.Children.Add(Gap(Line(note,giftSlot),0,18));
        int tab=f.Gifts>0?2:1,lastGifts=f.Gifts;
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
            message=FoxSave.HatId(id)>0?(On(id)?"Надето на лису":"Аксессуар снят"):On(id)?"Добавлено в домик":"Убрано в коллекцию";
            Save();Draw();
        }
        void OpenGift(){
            if(f.Gifts<1)return;
            var id=f.Open();lastGifts=f.Gifts;
            message=(f.Finds[id]==1?"Новая находка   /   ":"Получено   /   ")+things[id];
            tab=2;Save();Sound(true);Draw();Clock();
        }
        void Draw(){
            scene.Children.Clear();scene.Children.Add(Den(f));
            pet.Source=Camp.Fox(true,f.Coat,f.Hat);scene.Children.Add(pet);
            tabs.Children.Clear();shelf.Children.Clear();giftSlot.Children.Clear();
            string[] labels=["Облик","Интерьер","Находки"];
            for(int j=0;j<3;j++){
                int k=j;
                var b=ActionButton(labels[k],()=>{tab=k;message="";Draw();},tab==k);
                b.Width=170;tabs.Children.Add(Gap(b,0,0,j==labels.Length-1?0:8));
            }
            int[] items=tab==0?wear:tab==1?decor:all;
            int columns=tab==0?4:5;
            int width=tab==0?126:100,height=tab==2?76:tab==0?106:104;
            int obtained=f.Finds.Count(n=>n>0);
            heading.Text=tab switch{0=>"Выбери окрас и аксессуар",1=>"Нажми, чтобы поставить или убрать",_=>$"Найдено   {obtained} / {FoxSave.Count}    •    Твоя коллекция"};
            if(tab==0){
                var row=Line();shelf.Children.Add(row);
                for(int j=0;j<coats.Length;j++){
                    int k=j;
                    var pick=ButtonFor(Sharp(Camp.Fox(true,k),72),()=>{f.Coat=k;message="Окрас   /   "+coats[k];Save();Draw();},coats[j],f.Coat==j?accent:surface);
                    pick.Width=126;pick.Height=84;pick.ToolTip=coats[j];row.Children.Add(Gap(pick,0,0,j==coats.Length-1?0:8));
                }
            }
            StackPanel? line=null;
            int pos=0;
            foreach(int i in items){
                if(pos++%columns==0){line=Line();shelf.Children.Add(Gap(line,0,tab!=0&&pos==1?0:tab==2?5:7));}
                bool owned=Owned(i),chosen=owned&&On(i);
                string label=i>=20?(i==20?"Ковёр":"Фонарь"):things[i];
                var card=new Grid{Width=width-5,Height=height-5};
                var icon=ItemArt(i,tab==2?42:64);
                icon.VerticalAlignment=VerticalAlignment.Top;icon.Margin=new Thickness(0,tab==2?2:5,0,0);
                icon.Opacity=owned?1:Light?.7:.48;card.Children.Add(icon);
                var title=Text(label,16,chosen?accent:owned?ink:muted);
                title.HorizontalAlignment=HorizontalAlignment.Center;title.VerticalAlignment=VerticalAlignment.Bottom;
                card.Children.Add(new Viewbox{Child=title,MaxWidth=width-10,StretchDirection=StretchDirection.DownOnly,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,tab==2?3:7)});
                if(chosen||!owned){
                    var stamp=new Pixels(10,10);
                    if(chosen){
                        for(int j=0;j<3;j++)stamp.Rect(1+j,4+j,2,2,Light?0x096657u:0x68ffd1u);
                        for(int j=0;j<5;j++)stamp.Rect(3+j,6-j,2,2,Light?0x096657u:0x68ffd1u);
                    }else{
                        stamp.Rect(3,1,4,1,0x9299ab);stamp.Rect(2,2,1,3,0x9299ab);stamp.Rect(7,2,1,3,0x9299ab);
                        stamp.Rect(1,5,8,5,0x9299ab);stamp.Rect(4,6,2,2,0x33364b);
                    }
                    var badge=Sharp(stamp.Image(),16);
                    badge.HorizontalAlignment=HorizontalAlignment.Right;badge.VerticalAlignment=VerticalAlignment.Top;
                    badge.Margin=new Thickness(0,3,3,0);card.Children.Add(badge);
                }
                var tile=ButtonFor(card,()=>Toggle(i),label,owned?surface:panel);
                tile.Height=height;tile.Width=width;
                tile.ToolTip=label+"   /   "+(!owned?"Найди в подарке":chosen?"Убрать":FoxSave.HatId(i)>0?"Надеть":"Поставить");
                line!.Children.Add(Gap(tile,0,0,pos%columns==0?0:tab==0?8:7));
            }
            if(tab==0){
                var clear=ButtonFor(Text("Снять",16,ink),()=>{f.Hat=0;message="Аксессуар снят";Save();Draw();},"Снять",surface);
                clear.Width=width;clear.Height=height;clear.IsEnabled=f.Hat!=0;line!.Children.Add(clear);
            }

            note.Text=message!=""?message:obtained==FoxSave.Count?"Коллекция собрана!":"Уже найдено   "+obtained+" из "+FoxSave.Count+"   •   Без повторов";
            var gift=ActionButton(f.Gifts>0?"Открыть подарок   "+f.Gifts:"Подарков пока нет",OpenGift,f.Gifts>0);
            gift.IsEnabled=f.Gifts>0;gift.Width=306;
            var done=ActionButton("Готово",()=>Go(0),f.Gifts==0);done.Width=158;
            if(f.Gifts>0)giftSlot.Children.Add(Gap(gift,55));else {var tip=Text("Подарок каждые 30 минут",16,muted);tip.Width=306;giftSlot.Children.Add(Gap(tip,55));}giftSlot.Children.Add(Gap(done,12));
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
