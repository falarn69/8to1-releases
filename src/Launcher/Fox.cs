using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace LauncherLab;

public sealed partial class FoxSave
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
    void PlaceFox(Canvas sky) => PlaceOutdoorFox(sky);
    static bool LargeDecor(int id)=>id is >=0 and <=3 or >=7 and <=15 or 20 or 21;
    Image ItemArt(int id,int size=48){
        if (VanillaArt) return Sharp(VanillaIcons.Item(id).Image(), size);
        if (FoxAccessories.Contains(id)) return Sharp(FoxAccessories.Icon(id,cfg.Fox.TextureSize), size);
        if (size==64 && LargeDecor(id))
        {
            var detail=new Pixels(32,32);
            DrawRoomObject(detail,id,0,0);
            return FoxScene(detail.Image());
        }
        var p=new Pixels(16,16);PaintItem(p,id,0,0);
        var img=Sharp(FinishFind(p).Image(),size);img.Height=size;return img;
    }
    static void PaintItem(Pixels p,int id,int x,int y){
        const uint dark=0x291e34,gold=0xffbc53,sun=0xffed9b,cream=0xffefd4,wood=0x9e503d,oak=0xd98148,
            red=0xe4514c,pink=0xff899d,sea=0x39bdb7,ice=0x95ffea,blue=0x395188,green=0x4c9850,purple=0x9056bb;
        void R(int a,int b,int w,int h,uint c)=>p.Rect(x+a,y+b,w,h,c);
        void Boxed(int a,int b,int w,int h,uint c){R(a,b,w,h,dark);R(a+1,b+1,w-2,h-2,c);}
        void Star(int u,int v,uint c){R(u-1,v,3,1,c);R(u,v-1,1,3,c);}
        void Sprite(params string[] rows){
            const string symbols="xamsbtivwchyr";
            uint[] palette=[dark,0x33326a,0x4c54b7,0x698cff,0x35ccf2,0x76ffff,0xeaffff,0xa365ed,0x713b38,0xc96a39,0xffab4c,0xffeb87,0xfff0e2];
            for(int j=0;j<rows.Length;j++)for(int k=0;k<rows[j].Length;k++){
                int v=symbols.IndexOf(rows[j][k]);if(v>=0)R(k,j,1,1,palette[v]);
            }
        }
        switch(id){
            case 0: DrawFind(p, id, x, y); break;
            case 1:for(int u=0;u<16;u++)R(u,3+Math.Min(u,15-u)/2,1,2,wood);
                for(int u=1;u<15;u+=4)R(u,4+Math.Min(u,15-u)/2,3,4,u==1?red:u==5?ice:u==9?gold:pink);break;
            case 2: DrawFind(p, id, x, y); break;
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
            case 4: DrawFind(p, id, x, y); break;
            case 5:Boxed(7,6,7,10,sea);Boxed(1,2,14,7,sea);R(2,3,12,1,ice);R(2,6,12,2,0x21818b);R(8,11,5,2,ice);for(int i=8;i<14;i+=2)R(i,14,1,2,sea);break;
            case 6:Boxed(1,6,14,8,oak);R(2,7,12,4,gold);for(int u=2;u<14;u+=5){R(u-1,3,4,5,dark);R(u,3,2,6,gold);R(u,3,2,2,sun);}R(6,7,4,4,wood);R(7,7,2,3,sea);R(7,7,1,1,ice);R(2,12,12,1,sun);break;
            case 7: DrawFind(p, id, x, y); break;
            case 8: DrawFind(p, id, x, y); break;
            case 9: DrawFind(p, id, x, y); break;
            case 10:for(int i=0;i<3;i++){int a=2+i*5,b=7-i%2*4;R(a,b+2,3,13-b,gold);R(a,b+2,2,12-b,cream);R(a,b-1,3,3,0xff842d);R(a+1,b-2,1,4,sun);}break;
            case 11: DrawFind(p, id, x, y); break;
            case 12: DrawFind(p, id, x, y); break;
            case 13: DrawFind(p, id, x, y); break;
            case 14:
                for(int i=0;i<5;i++)R(10+i,5-i,1,1,cream);
                R(3,3,7,2,dark);R(4,4,5,1,wood);Boxed(0,5,16,10,oak);
                R(1,6,14,1,gold);R(2,8,7,5,dark);R(3,7,5,7,dark);
                for(int i=0;i<3;i++)R(3,8+i*2,5,1,0x646079);
                Boxed(9,7,6,4,dark);R(10,8,4,2,sea);R(12,8,1,2,sun);
                R(10,12,2,2,dark);R(13,12,2,2,dark);R(10,12,1,1,gold);R(13,12,1,1,gold);break;
            case 15:R(4,2,3,10,gold);R(3,4,2,6,sun);R(5,10,5,3,gold);R(7,12,5,1,sun);R(6,1,3,2,sun);R(11,10,2,2,sun);Star(11,5,cream);break;
            case 16:R(1,7,14,4,green);for(int i=2;i<15;i+=4){Star(i,i%3+5,pink);R(i,i%3+5,1,1,sun);}break;
            case 17:R(0,5,16,2,dark);foreach(int i in new[]{1,9}){Boxed(i,5,6,6,blue);R(i+1,6,4,2,sea);R(i+1,6,2,1,ice);R(i+3,8,1,1,ice);R(i,5,6,1,gold);}break;
            case 18:R(1,11,14,2,purple);for(int i=0;i<5;i++)R(3+i,9-i*2,10-i*2,2,purple);R(3,9,10,2,gold);Star(11,3,sun);break;
            case 19:Boxed(2,1,12,11,0x8296ce);R(4,4,8,7,0x293147);R(5,2,6,1,ice);R(2,5,2,3,blue);R(12,5,2,3,blue);foreach(int i in new[]{0,10}){Boxed(i,7,6,8,blue);R(i+1,8,3,5,sea);R(i+1,8,2,2,ice);R(i+2,13,3,1,0x17768b);}break;
            case 20:for(int u=1;u<16;u+=2)R(u,4,1,9,cream);Boxed(0,5,16,7,red);R(2,6,12,5,gold);R(3,7,10,3,wood);Star(8,8,sun);break;
            case 21:R(7,0,2,4,dark);Boxed(5,2,6,4,oak);Boxed(3,4,10,10,gold);R(2,5,12,2,dark);R(5,7,6,5,0xff842e);R(6,7,4,5,sun);R(7,8,2,4,cream);R(3,12,10,2,wood);R(5,14,6,1,dark);R(4,4,6,1,gold);break;
            case 22:Boxed(1,6,14,9,0x9e2841);R(2,8,11,5,red);Boxed(0,4,16,5,red);R(1,5,13,1,pink);R(6,5,4,9,gold);R(7,5,1,9,sun);Boxed(2,0,5,5,gold);Boxed(9,0,5,5,gold);R(6,2,4,3,gold);R(4,2,1,1,wood);R(11,2,1,1,wood);break;
            case 24:
                Boxed(1,2,14,13,wood);Boxed(3,0,12,14,cream);
                R(5,2,8,8,blue);R(5,4,8,4,sea);R(10,3,2,2,sun);
                R(5,7,8,3,green);R(6,6,3,2,green);R(6,11,6,1,oak);
                R(1,4,4,1,gold);R(1,9,4,1,gold);
                break;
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
        int tab=3,lastGifts=f.Gifts;
        bool arrived=f.JourneyEnd>0 && f.JourneyEnd<=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string message="";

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
            bool returned=f.JourneyEnd>0 && f.JourneyEnd<=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if(lastGifts!=f.Gifts||returned!=arrived){lastGifts=f.Gifts;arrived=returned;Draw();}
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
            f.Remember("Подарок   /   "+things[id],id);
            FoxClaimed(id);
            tab=2;Save();FoxSound("gift");Draw();Clock();
        }
        void Draw(){
            scene.Children.Clear();
            scene.Children.Add(RoomView(f));
            tabs.Children.Clear();shelf.Children.Clear();giftSlot.Children.Clear();
            string[] labels=["Облик","Интерьер","Находки","Дом"];
            foreach(int k in new[]{3,0,1,2}){
                var b=ActionButton(labels[k],()=>{tab=k;message="";Draw();},tab==k);
                b.Width=126;b.Padding=new Thickness(6,6,6,6);
                tabs.Children.Add(Gap(b,0,0,k==2?0:8));
            }
            DrawFooter();
            if(tab==3){
                heading.Text=NatureNames[f.Nature]+"   /   Доверие "+f.Trust+"   /   Находки "+f.FoundTotal()+" из "+FoxSave.TotalFinds;
                heading.ToolTip=NatureHints[f.Nature];
                FoxHub(shelf,scene,arrived);
                return;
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
                    var pick=ButtonFor(Sharp(FoxPose(new FoxSave{Coat=k}),80),()=>{f.Coat=k;message="Окрас   /   "+coats[k];Save();Draw();},coats[j],f.Coat==j?accent:surface);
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
                var icon=ItemArt(i,tab==2?32:64);
                icon.VerticalAlignment=VerticalAlignment.Top;icon.Margin=new Thickness(0,tab==2?7:5,0,0);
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
                    var badge=Sharp(stamp.Image(),20);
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

        }
        void DrawFooter(){
            note.Text=message!=""?message:tab switch {
                0=>"Больше окрасов и одежды в гардеробе",
                1=>"Комнату можно изменить на вкладке «Дом»",
                2=>"Первая коллекция   /   "+f.Finds.Count(n=>n>0)+" из 20",
                _=>arrived?"Лиса вернулась! Открой экспедиции.":"Нажимай на предметы в комнате"
            };
            note.ToolTip=note.Text;
            var gift=ActionButton(f.Gifts>0?"Открыть подарок   "+f.Gifts:"Подарков пока нет",OpenGift,f.Gifts>0);
            gift.IsEnabled=f.Gifts>0;gift.Width=306;
            var done=ActionButton("Готово",()=>Go(0),f.Gifts==0);done.Width=158;
            if(f.Gifts>0)giftSlot.Children.Add(Gap(gift,55));else {var tip=Text("Подарок каждые 30 минут",16,muted);tip.Width=306;giftSlot.Children.Add(Gap(tip,55));}giftSlot.Children.Add(Gap(done,12));
        }
        Draw();Clock();
        var ticker=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        ticker.Tick+=(_,_)=>Clock();
        d.Loaded+=(_,_)=>ticker.Start();d.Unloaded+=(_,_)=>ticker.Stop();
    }
}
