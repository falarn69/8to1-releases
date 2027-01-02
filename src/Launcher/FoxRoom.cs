using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LauncherLab;

public sealed partial class FoxSave
{
    // One small, validated visual snapshot for both local saves and house visits.
    // The zero value in an old save gives a wooden cabin, fire and fish tank.
    int cottage;
    public int Cottage
    {
        get => cottage;
        set
        {
            cottage = value & 0x7ffff;
            if (Furnishing(false) > 9) PlaceFurniture(false, 0);
            if (Furnishing(true) > 9) PlaceFurniture(true, 0);
            if (RoomToy > 6) RoomToy = 0;
        }
    }

    int ReadBits(int shift, int mask) => (cottage >> shift) & mask;
    void WriteBits(int shift, int mask, int value) =>
        cottage = (cottage & ~(mask << shift)) | ((value & mask) << shift);

    internal int Wall { get => ReadBits(0, 3); set => WriteBits(0, 3, value); }
    internal int Floor { get => ReadBits(2, 3); set => WriteBits(2, 3, value); }
    internal int WindowStyleId { get => ReadBits(4, 3); set => WriteBits(4, 3, value); }
    internal bool FireOff { get => ReadBits(14, 1) != 0; set => WriteBits(14, 1, value ? 1 : 0); }
    internal bool HasBed { get => ReadBits(15, 1) == 0; set => WriteBits(15, 1, value ? 0 : 1); }
    internal int RoomToy { get => ReadBits(16, 7); set => WriteBits(16, 7, value); }
    internal int Furnishing(bool right) => ReadBits(right ? 10 : 6, 15) ^ (right ? 1 : 0);
    internal void PlaceFurniture(bool right, int item) => WriteBits(right ? 10 : 6, 15, item ^ (right ? 1 : 0));
    internal int FurnitureCount => (Furnishing(false) == 3 ? 0 : 1) + (Furnishing(true) == 3 ? 0 : 1);
}

public partial class MainWindow
{
    const int Hearth = 0, Aquarium = 1, Bookcase = 2, EmptySlot = 3;
    static readonly string[] RoomItems = ["Камин", "Аквариум", "Стеллаж", "Убрать", "Кресло", "Пюпитр", "Телескоп", "Граммофон", "Фонтан", "Глобус"];
    static readonly string[] ToyNames = ["Убрать", "Мяч", "Волчок", "Кораблик", "Заяц", "Воздушный змей", "Звезда"];
    static readonly uint[] WallTones = [0x5d3040, 0x23505b, 0x423e66, 0x51413b];
    static readonly uint[] FloorTones = [0x814343, 0x563647, 0xa76648, 0x414865];
    static readonly uint[] Drapes = [0xad3f4c, 0x23787b, 0x6554a2, 0x946432];

    static void RoomMini(Pixels p, int id, int x, int y)
    {
        void R(int a, int b, int w, int h, uint color) => p.Rect(x+a, y+b, w, h, color);
        const uint ink=0x291e34, shade=0x66374a, wood=0xb8623f, gold=0xffbc53, sun=0xffe6a1,
            sea=0x3bdedc, aqua=0x186caa, red=0xcc414f, bright=0xff7765;
        void Base()
        {
            R(6,9,4,5,ink); R(7,9,2,5,wood); R(3,13,10,3,ink); R(4,13,8,2,wood); R(5,13,6,1,gold);
        }
        switch (id)
        {
            case 40:
                R(2,4,12,11,ink); R(0,2,16,3,shade); R(0,2,16,1,gold);
                R(3,5,10,9,wood); R(5,7,6,7,ink); R(6,11,4,3,red); R(7,9,2,5,gold); R(8,12,1,2,sun);
                R(1,14,14,2,shade); R(1,14,14,1,wood); break;
            case 41:
                R(0,2,16,13,ink); R(1,4,14,8,aqua); R(1,4,14,2,sea); R(2,5,4,1,sun);
                R(1,12,14,1,gold); R(6,8,5,3,bright); R(4,8,2,3,gold); R(9,8,1,1,ink); break;
            case 42:
                R(1,1,14,15,shade); R(1,1,14,1,gold); R(2,3,12,11,ink);
                PaintItem(p, 2, x, y); R(1,14,14,1,wood); break;
            case 43:
                for(int i=0;i<10;i++){R(i+3,i+3,2,2,bright);R(12-i,3+i,2,2,bright);}break;
            case 44:
                R(2,1,12,13,ink); R(3,2,10,9,red); R(4,2,8,2,bright);
                R(5,6,1,1,shade); R(10,6,1,1,shade); R(0,8,16,6,ink); R(1,9,14,4,red);
                R(1,9,3,2,bright); R(12,9,3,2,bright); R(4,10,8,3,shade); R(4,10,8,1,bright);
                R(2,14,2,2,wood); R(12,14,2,2,wood); break;
            case 45:
                Base(); R(1,3,14,8,ink); R(2,3,12,6,sun); R(7,3,2,6,gold);
                R(3,5,3,1,wood); R(3,7,3,1,wood); R(10,5,3,1,wood);
                R(0,9,16,2,wood); R(1,9,14,1,gold); break;
            case 46:
                for(int i=0;i<7;i++){R(7-i/2,9+i,2,1,wood); R(8+i/2,9+i,2,1,gold);}
                for(int i=0;i<12;i++){int j=7-i/2; R(2+i,j,1,4,ink);R(2+i,j+1,1,2,wood);}
                R(11,1,3,6,gold);R(13,0,2,6,ink);R(14,1,1,4,sea);R(1,8,3,2,gold);break;
            case 47:
                R(2,10,13,6,ink);R(3,11,11,4,wood);R(6,12,4,2,gold);R(12,5,2,6,gold);
                for(int i=0;i<9;i++){R(3+i,1+i/2,1,9-i,gold);R(3+i,2+i/2,1,5-i/2,wood);}
                R(2,1,3,9,sun); R(2,2,2,7,shade); R(1,4,2,3,ink); break;
            case 48:
                Base();R(1,8,14,3,ink); R(2,9,12,2,aqua); R(1,8,14,1,sea);
                R(7,1,2,8,sea); R(5,2,6,2,sea); R(4,4,2,2,sun); R(10,4,2,2,sun);
                R(7,2,1,4,sun); R(3,6,1,2,sea); R(12,6,1,2,sea); break;
            case 49:
                Base();R(4,1,8,11,ink); R(2,3,12,7,ink); R(5,2,6,9,aqua);R(3,4,10,5,aqua);
                R(4,4,4,3,sea); R(7,6,2,4,sea); R(10,3,2,2,sea); R(5,3,2,1,sun);
                for(int i=0;i<12;i++)R(2+i,9-i/2,1,1,gold); break;
        }
    }

    Image Den(FoxSave f)
    {
        if(VanillaArt)return VanillaDen(f);
        var p = new Pixels(224, 152);
        void R(int x, int y, int w, int h, uint color) => p.Rect(x, y, w, h, color);
        bool Has(int i) => (f.Room & (1 << i)) != 0;
        const uint ink=0x20182c, shade=0x392239, edge=0xcc7650, gold=0xffbc53;
        var rng = new Random(8101);
        R(0,0,224,152,ink);
        for (int y=3; y<150; y+=10)
        {
            bool floor=y>=103;
            uint surface=floor?FloorTones[f.Floor]:WallTones[f.Wall];
            int pitch=floor?65:f.Wall==3?24:47;
            for (int x=2-(y%4)*5; x<222; x+=pitch)
            {
                uint board=Pixels.Mix(surface, ink, rng.NextDouble()*.22);
                R(x,y,pitch-1,9,board);
                R(x,y,pitch-1,1,Pixels.Mix(board,0xffd69a,floor?.28:.15));
                R(x,y+8,pitch-1,1,Pixels.Mix(board,ink,.4));
                for (int i=0;i<3;i++)
                    R(x+rng.Next(1,pitch-12),y+rng.Next(2,7),rng.Next(3,10),1,Pixels.Mix(board,ink,.23));
            }
        }
        foreach(int x in new[]{3,57,155,210})
        {
            R(x,0,11,107,ink);R(x+2,0,7,106,0x6f3735);R(x+3,0,2,106,0xa4563b);
            for(int y=9;y<107;y+=83){
                R(x,y,11,7,shade);R(x+1,y+1,9,2,0x655064);R(x+4,y+2,2,2,gold);
            }
        }
        R(63,11,98,78,ink);
        DrawFoxWindow(p,f);
        void Shelf(int x,int y,int w)
        {
            p.Contact(x+w/2,y+6,w/2,3);
            R(x,y,w,6,ink);R(x+1,y,w-2,3,0xad583e);R(x+1,y,w-2,1,0xffbf74);
            foreach(int a in new[]{x+4,x+w-9})R(a,y+5,5,4,shade);
        }
        Shelf(57,80,110);Shelf(12,65,46);Shelf(166,65,45);
        R(0,0,224,8,shade);R(2,6,220,1,edge);
        if(Has(0))
        {
            R(38,118,148,21,shade);R(42,115,140,26,0x732f46);R(45,117,134,22,0xe79b57);
            R(47,119,130,18,0xb03d42);R(52,121,120,14,0x882c43);
            for(int x=46;x<180;x+=6){R(x,141,3,3,0xf5bd77);R(x,113,3,2,0xf5bd77);}
            foreach (int x in new[]{51,172})
            {
                for (int dy=-3;dy<=3;dy++)
                    R(x-3+Math.Abs(dy),128+dy,7-2*Math.Abs(dy),1,0xF5A25C);
                R(x-1,127,3,3,0x9E3D43);
            }
            for (int x=58;x<170;x+=6)
            {
                R(x,120,2,1,0xD8744F);
                R(x,136,2,1,0xD8744F);
            }
        }
        int bedX=f.AnchorX(2)/2,bedY=f.AnchorY(2)/2;
        void Bed(int x,int y,int w,int h,uint color)=>R(bedX+x,bedY+y,w,h,color);
        LightRoom(p,f);
        if(f.HasBed)
        {
            p.Contact(bedX,bedY+9,37,6);
            p.Oval(bedX,bedY,36,13,ink);
            p.Oval(bedX,bedY,34,11,0x842E42);
            p.Oval(bedX,bedY-2,34,10,0xE56A54);
            p.Oval(bedX,bedY-2,31,8,0xF9A368);
            p.Oval(bedX,bedY-3,29,7,0x8E3542);
            p.Oval(bedX,bedY-2,26,5,0xAE4344);
            for(int x=-26;x<=26;x+=4){
                int y=9-x*x/180;
                Bed(x,y,2,1,0xFFBD77);
            }
            Bed(-3,6,6,5,ink);Bed(-2,7,4,3,gold);Bed(-1,7,2,1,0xFFF9BD);
        }
        void Item(int id,int x,int y)
        {
            if (id is 8 or 12 or 14 or 21) DrawRoomObject(p,id,x,y);
            else if (id<20) PaintItem(p,id,x,y);
            else PaintFoxBonus(p,id,x,y);
        }
        if(Has(1)){
            R(39,0,2,26,ink);for(int y=5;y<25;y+=6)R(38,y,4,3,0xc0804a);
            Item(21,24,17);
        }
        if(Has(2))Item(0,35,49);
        if(Has(3))for(int x=10;x<212;x++){
            int y=5+(int)(11*Math.Abs(Math.Sin((x-10)*Math.PI/101)));
            R(x,y,1,2,ink);
            if(x%13==0){R(x-1,y+2,4,5,x%2==0?0xff9949u:0x41bdb2u);R(x,y+2,2,3,0xfff4af);}
        }
        if(Has(4))Item(2,193,49);
        if(Has(5)){Item(3,169,49);p.Glow(177,57,18,0x528aff,.33);}
        if(Has(FoxSave.Slot(7)))Item(7,15,49);
        if(Has(FoxSave.Slot(8)))Item(8,173,14);
        if(Has(FoxSave.Slot(9)))Item(9,124,64);
        if(Has(FoxSave.Slot(10))){Item(10,63,64);p.Glow(71,69,22,0xff9842,.4);}
        if(Has(FoxSave.Slot(11)))Item(11,12,22);
        if(Has(FoxSave.Slot(12))){p.Contact(22,144,16,3);Item(12,6,116);}
        if(Has(FoxSave.Slot(13))){p.Contact(45,144,8,2);Item(13,37,130);}
        if(Has(FoxSave.Slot(14))){p.Contact(200,144,17,3);Item(14,184,116);}
        if(Has(FoxSave.Slot(15)))
        {
            R(129,13,1,10,0xAF7657);
            R(128,20,3,2,gold);
            VanillaIcons.Find(15).Stamp(p,122,21,1);
        }
        if(Has(1))p.Glow(40,35,46,0xffad39,.42);
        if(DateTime.Today.Month==10)Item(31,108,64);
        else Item(Season switch{"Весна"=>26,"Лето"=>27,"Осень"=>28,_=>29},108,64);
        foreach(int y in new[]{0,150})R(0,y,224,2,ink);
        R(0,0,2,152,ink);R(222,0,2,152,ink);
        return FoxScene(p.Image());
    }

    void DrawFoxWindow(Pixels p,FoxSave f)
    {
        void R(int x,int y,int w,int h,uint color)=>p.Rect(x,y,w,h,color);
        bool night=Phase=="Ночь",sunset=Phase=="Закат",dawn=Phase=="Рассвет",winter=Season=="Зима";
        bool wet=cfg.Weather is "Гроза" or "Дождь";
        uint top=dawn?0x655E9Cu:night?0x102045u:sunset?0x693e82u:0x267bc9u;
        uint horizon=dawn?0xFFE0A6u:night?0x8770bdu:sunset?0xffb364u:0xffefbdu;
        uint tint=dawn?0x9E789Au:night?0x1e2048u:0x425579u;
        uint trees=Season switch{"Зима"=>0x38698eu,"Осень"=>0xa34937u,"Лето"=>0x167265u,_=>0x5d9d65u};
        var rng=new Random(416);
        for(int y=0;y<64;y++){
            uint hue = dawn
                ? y<21 ? Pixels.Mix(top,0xF3979A,y/21d) : Pixels.Mix(0xF3979A,horizon,(y-21)/16d)
                : Pixels.Mix(top,horizon,Math.Min(1,y/44d));
            R(67,y+16,90,1,wet?Pixels.Mix(hue,tint,.62):hue);
        }
        if(night)for(int j=0;j<36;j++)R(rng.Next(68,155),rng.Next(16,51),1,1,0xffe6d9);
        if(!wet){
            int level=dawn?45:sunset?43:32;
            if (dawn)
            {
                R(74,33,12,1,0xFFC0AC); R(77,32,5,1,0xEBA2B4);
                R(108,38,19,1,0xFFE1AD); R(115,37,8,1,0xFFA5A0);
                R(138,29,12,1,0xF197AE);
            }
            p.Glow(96,level,21,night?0x7ae8ffu:0xffd95du,.63);
            for(int y=-7;y<=7;y++){
                int w=(int)Math.Sqrt(57-y*y);
                R(96-w,y+level,2*w+1,1,night?0xdbf8ffu:0xfff8bdu);
            }
        }
        var view = new Pixels(90,64);
        uint rock = dawn ? 0x76618Bu : night ? 0x48467Bu : sunset ? 0x8B5478u : 0x6482ABu;
        uint sunlit = dawn ? 0xEA9090u : night ? 0x7774ADu : sunset ? 0xDE866Du : 0x9ABBD4u;
        uint snow = dawn ? 0xFFEACBu : night ? 0xCCD4F6u : sunset ? 0xFFE1B7u : 0xF9FDFFu;
        uint ice = Pixels.Mix(rock,snow,.52);
        view.Shape(sunlit,(0,29),(12,37),(24,30),(38,40),(51,33),(61,39),(79,26),(90,36),(90,64),(0,64));
        view.Shape(rock,(59,41),(79,26),(76,34),(80,38),(77,45));
        view.Shape(ice,(68,35),(79,26),(87,33),(81,31),(80,33),(78,30),(74,34),(74,32));
        view.Shape(rock,(0,52),(18,38),(23,38),(38,23),(46,31),(50,32),(63,43),(72,39),(90,47),(90,64),(0,64));
        view.Shape(sunlit,(7,48),(19,38),(23,38),(38,23),(35,33),(29,38),(31,38),(25,45),(21,42));
        view.Shape(ice,(38,23),(46,31),(50,32),(57,39),(47,34),(48,37),(42,32),(41,34),(36,29));
        view.Shape(snow,(24,37),(38,23),(37,29),(33,33),(33,31),(30,35),(30,33));
        view.Stroke(38,25,42,30,snow);
        view.Stroke(40,36,45,41,sunlit);
        view.Stroke(31,40,27,44,ice);
        uint far = Pixels.Mix(trees, tint, dawn?.72:night?.66:.38);
        for(int x=0;x<90;x++)
        {
            int y=46+(int)(3*Math.Sin(x*.18)+2*Math.Cos(x*.09));
            view.Rect(x,y,1,64-y,far);
            if(x%3==0)view.Spruce(x,y+3,rng.Next(5,11),far,far);
        }
        uint pine = Pixels.Mix(trees,0x101930,night?.78:.38);
        uint bough = Pixels.Mix(trees,0x273661,night?.48:.12);
        for(int x=0;x<92;x+=rng.Next(7,12))
            view.Spruce(x,64,rng.Next(13,25)+(x<14||x>76?8:0),pine,bough,winter);
        view.Stamp(p,67,16,1);
        if(wet || cfg.Weather=="Снег"){
            for(int j=0;j<52;j++){
                int x=rng.Next(69,155),y=rng.Next(18,76);
                R(x,y,1,wet?3:1,wet?0x859ec1u:0xffffffu);
            }
        }
        if(f.WindowStyleId is 0 or 2){
            R(110,14,4,67,0x382134);R(110,16,1,64,0xcc7650);
            R(66,46,92,3,0x382134);R(67,48,90,1,0xcc7650);
        }
        if(f.WindowStyleId==3){
            for(int i=0;i<28;i++){
                int h=(int)(22-Math.Sqrt(22*22-Math.Pow(Math.Max(0,22-i),2)));
                foreach(int u in new[]{67+i,156-i}){R(u,16,1,h,0x332139);R(u,h+16,1,2,0xd3874a);}
            }
        }
        if(f.WindowStyleId<2)foreach(int x in new[]{62,148}){
            uint fabric=Drapes[f.Wall];
            for(int y=13;y<77;y++){
                int w=7+Math.Abs(57-y)/5;
                int a=x==62?x:162-w;
                R(a,y,w,1,Pixels.Mix(fabric,0x170e25,.6));R(a+2,y,w-4,1,fabric);
                R(a+3,y,2,1,Pixels.Mix(fabric,0xffb066,.4));
                if(y>=55&&y<59)R(a-1,y,w+2,1,0xffbb5c);
            }
        }
    }

    static BitmapSource FurnitureFrame(int item, bool fireOff, int frame, bool action)
    {
        var p=new Pixels(54,56);
        void R(int x,int y,int w,int h,uint color)=>p.Rect(x,y,w,h,color);
        const uint ink=0x241d35,shade=0x583346,oak=0xb65a3c,light=0xf7a758;
        p.Contact(27,49,item is 5 or 8 or 9 ? 18 : 26,3);
        if(item==Hearth){
            R(3,10,48,39,ink);R(5,12,44,35,shade);
            for(int y=15;y<45;y+=6)
                for(int x=5;x<48;x+=11){
                    int a=x-(y%4==1?4:0);
                    R(Math.Max(5,a),y,Math.Min(49,a+10)-Math.Max(5,a),5,0x975145);
                }
            R(1,7,52,7,ink);R(2,8,50,4,oak);R(3,8,48,1,light);
            R(9,24,36,23,ink);R(13,21,28,5,ink);R(17,19,20,4,ink);
            R(2,45,50,6,ink);R(3,46,48,3,0x825058);
            R(12,41,31,3,0x934032);R(19,40,18,3,oak);
            if(!fireOff){
                p.Glow(27,36,20,0xff8425,.5);
                for(int i=0;i<3;i++){
                    int u=i*9+17,height=(int)(10+(i==1?6:1)+Math.Sin((frame+4*i)*.68)*3);
                    for(int j=0;j<height;j++){
                        int w=(height-j)*5/height;
                        int cx=u+(int)(2*Math.Sin((frame+j)*.5));
                        R(cx-w,41-j,2*w+1,1,0xf84221);
                        if(w>1)R(cx-w+1,41-j,2*w-1,1,0xff9726);
                        if(w>2)R(cx-w+3,41-j,2*w-5,1,0xffeb74);
                    }
                }
                for(int i=0;i<3;i++)R(18+i*8,36-(frame*2+i*5)%14,1,2,0xffffac);
                R(13,45,28,1,light);
            }
        }
        else if(item==Aquarium){
            R(2,9,50,40,ink);R(5,12,44,30,0x163b6d);
            for(int y=0;y<27;y++)R(5,13+y,44,1,Pixels.Mix(0x2ec8cd,0x142455,y/26d));
            R(4,10,46,2,0x87513d);R(5,13,44,1,0x9fffe9);
            R(6,14,1,20,0x74d9de);R(9,14,1,6,0x74d9de);
            R(5,39,44,3,0xfbba76);R(4,44,46,4,oak);R(5,44,44,1,light);
            foreach(int x in new[]{10,15,39,43})
                for(int y=0;y<6+x%8;y++)R(x+(int)(2*Math.Sin(.4*y+.35*frame)),39-y,2,1,y%3==0?0x61e1a3u:0x24af95u);
            for(int i=0;i<3;i++){
                double phase=frame*.14+i*2.7;
                int x=22+(int)((action?4:12)*Math.Sin(phase));
                int y=(action?17:20)+(action?4:6)*i+(int)(1.6*Math.Cos(phase));
                int dir=Math.Cos(phase)>0?1:-1;
                uint color=i==0?0xff9358u:i==1?0xffd25au:0x65e8f4u;
                R(x,y,8,3,color);R(x+2,y-1,4,5,color);R(x+(dir>0?-2:8),y-1,2,5,color);
                R(x+(dir>0?6:1),y,1,1,ink);R(x+2,y,2,1,0xffedb5);
                R(12+i*11,36-(frame+i*7)%21,1,1,0xb7f3ff);
                if(action)R(20+i*5,14+(frame+i)%6,1,1,0xffaf39);
            }
        }
        else if(item==Bookcase){
            R(4,4,46,45,ink);R(6,5,42,42,shade);
            for(int j=0;j<2;j++){
                R(9,8+19*j,36,17,ink);
                for(int i=0;i<6;i++){
                    int h=10+(i*7+j)%6+(action&&i==2?2:0);
                    uint[] hues=[0xd36842,0x368d85,0xf1ad60,0x6478b0,0x9e4d72,0x7d9960];
                    int spine=10+i*6,top=25+19*j-h;
                    uint hue=hues[(i+j)%6];
                    R(spine,top,5,h,hue);
                    R(spine,top,1,h,Pixels.Mix(hue,light,.4));
                    R(spine+4,top,1,h,Pixels.Mix(hue,ink,.45));
                    R(spine,top+1,5,1,0xffd28e);
                    R(spine+1,top+4,3,2,i%2==0?0xffdda1u:shade);
                    R(spine,22+19*j,5,1,0xffd28e);
                }
            }
            R(3,3,48,3,oak);R(3,3,48,1,light);R(7,25,40,2,oak);R(7,44,40,2,oak);
        }
        else{
            DrawFurnishing(p,item);
            if(action)for(int j=0;j<3;j++){
                int x=6+j*15,y=15-(frame+5*j)%12;
                R(x,y,1,5,0xffef99);R(x-2,y+2,5,1,0xffef99);
            }
        }
        return p.Image();
    }

    FrameworkElement RoomView(FoxSave f,bool interactive=true)
    {
        var canvas=new Canvas{Width=448,Height=304,ClipToBounds=true};
        void Add(FrameworkElement child,int x,int y)
        {
            Canvas.SetLeft(child,x);Canvas.SetTop(child,y);canvas.Children.Add(child);
        }
        var backdrop = Den(f);
        Add(backdrop,0,0);
        bool animate=AnimateWorld && !cfg.Fox.ReducedMotion && !f.ReducedMotion;
        var slots=new Image?[2];
        var poses=new Dictionary<(bool,int,int,bool),BitmapSource>();
        var idle=FoxPose(f);
        var pet=FoxScene(idle);
        poses[(true,0,0,false)]=(BitmapSource)pet.Source;
        bool sleeping=false;
        int frame=0,focus=-1,until=0;
        int paws = ScenePosition(f.HasBed ? f.AnchorY(2)-4 : Math.Min(272,f.AnchorY(2)+16));
        void Draw()
        {
            bool away=f.JourneyEnd>FoxNow;
            pet.Visibility=away?Visibility.Hidden:Visibility.Visible;
            if(until<=frame)focus=-1;
            for(int i=0;i<2;i++){
                if(slots[i] is not {} image)continue;
                int item=f.Furnishing(i==1);
                if(frame!=0 && item is not (Hearth or Aquarium) && i!=focus && frame!=until)continue;
                image.Source=VanillaArt ? VanillaFurniture(item,f.FireOff,frame,i==focus)
                    : FoxTexture(FurnitureFrame(item,f.FireOff,frame,i==focus));
            }
            if(away)return;
            int look=focus<0?0:Math.Sign(f.AnchorX(focus)-f.AnchorX(2));
            int wag=animate&&!sleeping?(int)Math.Round(Math.Sin(frame*.5)*2):0;
            bool blink=animate&&frame%21==19;
            var key=(!sleeping,look,wag,blink);
            if(!poses.TryGetValue(key,out var pose))
                poses[key]=pose=FoxTexture(FoxPose(f,!sleeping,look,wag,blink));
            pet.Source=pose;
            pet.RenderTransform=look>0?new ScaleTransform(-1,1):Transform.Identity;
            Canvas.SetLeft(pet,ScenePosition(Math.Clamp(f.AnchorX(2)-80+look*4,0,288)));
            Canvas.SetTop(pet,paws-124);
        }
        void Interact(int i)
        {
            int item=f.Furnishing(i==1);
            if (item==Hearth)
            {
                f.FireOff=!f.FireOff;
                backdrop.Source=Den(f).Source;
                if(f==cfg.Fox)Save();
            }
            focus=i;until=frame+16;sleeping=false;
            Draw();
        }
        for(int i=0;i<2;i++){
            int side=i,item=f.Furnishing(side==1);
            if(item==EmptySlot)continue;
            var image=new Image{Width=108,Height=112};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
            slots[i]=image;
            int x=ScenePosition(f.AnchorX(i)-54),y=ScenePosition(f.AnchorY(i)-104);
            if(!interactive){Add(image,x,y);continue;}
            string tip=item switch{
                Hearth=>"Камин • Зажечь или потушить",Aquarium=>"Аквариум • Покормить рыбок",
                _=>RoomItems[item]+" • Позвать лису"};
            var button=ButtonFor(image,()=>Interact(side),RoomItems[item]);
            button.Style=(Style)FindResource("Pet");button.ToolTip=tip;
            Add(button,x,y);
        }
        pet.RenderTransformOrigin=new Point(.5,.5);
        pet.IsHitTestVisible=false;
        Add(pet,144,108);
        AddFloorToy(canvas,f);
        if(interactive && f.JourneyEnd<=FoxNow){
            var petArea=ButtonFor(new Border{Background=Brushes.Transparent,Width=146,Height=102},()=>{
                if(f.HasBed){
                    sleeping=!sleeping;
                    if(f==cfg.Fox){if(sleeping)FoxSlept();else FoxPet();}
                }
                else if(f==cfg.Fox)FoxPet();
                focus=-1;Draw();
            },f.HasBed?"Лежанка":"Погладить");
            petArea.Style=(Style)FindResource("Pet");
            petArea.ToolTip=f.HasBed?"Лежанка • Уложить или разбудить":"Погладить лису";
            Add(petArea,f.AnchorX(2)-73,paws-82);
        }
        Draw();
        if(animate){
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
            timer.Tick+=(_,_)=>{if(IsActive&&WindowState!=WindowState.Minimized){frame++;Draw();}};
            canvas.Loaded+=(_,_)=>timer.Start();
            canvas.Unloaded+=(_,_)=>timer.Stop();
        }
        return canvas;
    }

    void RoomEditor()
    {
        var f=cfg.Fox;
        int original=f.Cottage;
        var plan=f.FloorPlan;
        var body=Dialog("Обустройство домика",1060);
        var preview=new StackPanel{Width=448};
        var tools=new StackPanel{Width=528};
        body.Children.Add(Line(preview,Gap(tools,24)));
        bool right=false;
        int page=0;
        var note=Text("",16,muted);
        note.Width=730;
        var done=ActionButton("Готово",FoxHouse,true);
        done.Width=128;
        Button reset=null!;
        reset=ActionButton("Вернуть",()=>{f.Cottage=original;f.FloorPlan=plan;Save();Draw();});
        reset.Width=126;
        reset.ToolTip="Вернуть обстановку, которая была при входе";
        body.Children.Add(Gap(Line(note,reset,Gap(done,10)),0,16));

        void Draw()
        {
            preview.Children.Clear();
            tools.Children.Clear();
            var room=(Canvas)RoomView(f,page!=1);
            preview.Children.Add(room);
            string tip = page switch
            {
                1 => "Перетащи мебель или лису. Чтобы поменять их местами, перенеси один предмет на другой.",
                2 => "Выбери игрушку справа. Она займёт свободное место перед лисой.",
                _ => "Выбери стены, пол и вид окна. Изменения сразу видны в комнате."
            };
            preview.Children.Add(Gap(Explain(tip),0,12));
            note.Text="Изменения сохраняются сразу";
            reset.IsEnabled=f.Cottage!=original||!plan.SequenceEqual(f.FloorPlan);
            if(page==1)
            {
                for(int index=0;index<3;index++)
                {
                    int slot=index;
                    int width=slot==2?144:108;
                    int topOffset=slot==2 ? (f.HasBed ? 84 : 82-Math.Min(16,272-f.AnchorY(2))) : 102;
                    string label=slot==2?"Место лисы":RoomItems[f.Furnishing(slot==1)];
                    var handle=new Border{Width=width,Height=104,BorderThickness=new Thickness(2),
                        BorderBrush=slot==(right?1:0)?accent:C("708AB8D8"),Background=Brushes.Transparent,
                        ToolTip=label+" • Перетащить",Cursor=System.Windows.Input.Cursors.SizeAll};
                    Canvas.SetLeft(handle,f.AnchorX(slot)-width/2);
                    Canvas.SetTop(handle,f.AnchorY(slot)-topOffset);
                    room.Children.Add(handle);
                    Point origin=default;
                    bool releasing=false;
                    handle.LostMouseCapture+=(_,_)=>{
                        if(releasing)return;
                        Canvas.SetLeft(handle,f.AnchorX(slot)-width/2);
                        Canvas.SetTop(handle,f.AnchorY(slot)-topOffset);
                        handle.Background=Brushes.Transparent;
                        Panel.SetZIndex(handle,0);
                    };
                    handle.MouseLeftButtonDown+=(_,e)=>{
                        origin=e.GetPosition(room);
                        if(!handle.CaptureMouse())return;
                        Panel.SetZIndex(handle,10);
                        handle.BorderBrush=accent;
                        handle.Background=C("3635BBC8");
                        e.Handled=true;
                    };
                    handle.MouseMove+=(_,e)=>{
                        if(!handle.IsMouseCaptured)return;
                        var offset=e.GetPosition(room)-origin;
                        Canvas.SetLeft(handle,Math.Clamp(f.AnchorX(slot)-width/2+offset.X,2,446-width));
                        Canvas.SetTop(handle,Math.Clamp(f.AnchorY(slot)-topOffset+offset.Y,216-topOffset,272-topOffset));
                    };
                    handle.MouseLeftButtonUp+=(_,e)=>{
                        if(!handle.IsMouseCaptured)return;
                        var offset=e.GetPosition(room)-origin;
                        releasing=true;
                        handle.ReleaseMouseCapture();
                        if(slot!=2)right=slot==1;
                        bool valid=f.MoveAnchor(slot,f.AnchorX(slot)+offset.X,f.AnchorY(slot)+offset.Y);
                        if(valid)Save();
                        Draw();
                        if(!valid)note.Text="Слишком близко. Перетащи дальше или в центр другого предмета.";
                        e.Handled=true;
                    };
                }
            }
            var tabs=new UniformGrid{Columns=3};
            string[] labels=["Стиль","Мебель","Игрушки"];
            for(int i=0;i<3;i++){
                int tab=i;
                tabs.Children.Add(Gap(ActionButton(labels[i],()=>{page=tab;Draw();},tab==page),0,0,i==2?0:6));
            }
            tools.Children.Add(Gap(tabs,0,0,0,14));
            void Set(Action change){change();Save();Draw();}
            if(page==0){
                void Options(string title,string[] names,int selected,Action<int> select)
                {
                    tools.Children.Add(Text(title,16,muted));
                    var row=new UniformGrid{Columns=names.Length};
                    for(int i=0;i<names.Length;i++){
                        int k=i;
                        var b=ActionButton(names[i],()=>Set(()=>select(k)),selected==i);
                        b.Padding=new Thickness(3);
                        row.Children.Add(Gap(b,0,0,i==names.Length-1?0:6));
                    }
                    tools.Children.Add(Gap(row,0,5,0,10));
                }
                Options("Стены",["Вишня","Хвоя","Сумерки","Камень"],f.Wall,n=>f.Wall=n);
                Options("Пол",["Клён","Орех","Сосна","Сланец"],f.Floor,n=>f.Floor=n);
                Options("Окно",["Шторы","Панорама","Рама","Арка"],f.WindowStyleId,n=>f.WindowStyleId=n);
                Options("Лежанка",["Поставить","Убрать"],f.HasBed?0:1,n=>f.HasBed=n==0);
                return;
            }
            if(page==1){
                var sides=new UniformGrid{Columns=3};
                sides.Children.Add(Gap(ActionButton("Место 1",()=>{right=false;Draw();},!right),0,0,6));
                sides.Children.Add(Gap(ActionButton("Место 2",()=>{right=true;Draw();},right),0,0,6));
                sides.Children.Add(ActionButton("Поменять",()=>Set(()=>{
                    int left=f.Furnishing(false);
                    f.PlaceFurniture(false,f.Furnishing(true));f.PlaceFurniture(true,left);
                })));
                tools.Children.Add(Gap(sides,0,0,0,12));
            }
            bool toy=page==2;
            var list=new UniformGrid{Columns=toy?3:5};
            tools.Children.Add(list);
            var names=toy?ToyNames:RoomItems;
            for(int i=toy?1:0;i<names.Length;i++){
                int k=i,id=toy?i+49:40+i;
                var sprite=new Pixels(16,16);
                if (toy)
                {
                    VanillaIcons.Find(id).Stamp(sprite,0,0,1);
                }
                else if (id == 43) RoomMini(sprite,id,0,0);
                bool unlocked=id<44||f.HasFind(id);
                bool selected=toy?f.RoomToy==i:f.Furnishing(right)==i;
                var cell=new StackPanel();
                var icon=toy || i==EmptySlot ? Sharp(sprite.Image(),toy?48:32) : Sharp(FurnitureFrame(i,false,0,false),54);
                if(!toy && i!=EmptySlot)icon.Height=56;
                else icon.Margin=toy?new Thickness(0,4,0,4):new Thickness(0,12,0,12);
                if(!unlocked)icon.Opacity=.32;
                cell.Children.Add(icon);
                var caption=Text(names[i],16,selected?onAccent:unlocked?ink:muted);
                cell.Children.Add(Gap(new Viewbox{Child=caption,MaxWidth=toy?150:88,StretchDirection=StretchDirection.DownOnly},0,6));
                var button=ButtonFor(cell,()=>{
                    if(!unlocked){note.Text=names[k]+" • Найди в экспедиции или в подарке";return;}
                    Set(()=>{
                        if(toy){f.RoomToy=k;return;}
                        if(k!=EmptySlot && f.Furnishing(!right)==k)f.PlaceFurniture(!right,f.Furnishing(right));
                        f.PlaceFurniture(right,k);
                    });
                },names[i],selected?accent:unlocked?surface:panel);
                button.ToolTip=unlocked?names[i]:names[i]+" • Пока не найдено";
                button.Height=92;
                list.Children.Add(Gap(button,0,0,5,6));
            }
            if (toy)
            {
                var remove=ActionButton("Убрать игрушку",()=>Set(()=>f.RoomToy=0));
                remove.IsEnabled=f.RoomToy!=0;
                tools.Children.Add(Gap(remove,0,8));
                tools.Children.Add(Gap(Explain("Новые игрушки можно найти в экспедициях и подарках."),0,10));
            }
            else tools.Children.Add(Gap(Explain("Выбери место в комнате и нажми на предмет. Рамка показывает выбранное место."),0,8));
        }
        Draw();
    }
}
