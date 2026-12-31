using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    Image PondSprite(int state,int size)
    {
        if(VanillaArt)return VanillaMarker(state,size);
        var p=new Pixels(size/2,size/2);
        int x=size/4,y=x;
        const uint ink=0x251D39, gleam=0xDEFDF6;
        if(state==2 && size==32)
        {
            p.Oval(9,8,6,4,ink);p.Oval(9,8,5,3,0xF47D3B);p.Rect(1,5,2,7,0xF47D3B);
            p.Rect(7,6,2,5,gleam);p.Rect(11,7,2,2,ink);p.Rect(5,3,3,2,0xDC4C41);
        }
        else if(state==2)
        {
            p.Shape(ink,(x-13,y-8),(x-3,y-2),(x-3,y+3),(x-13,y+8),(x-11,y));
            p.Shape(0xF77946,(x-12,y-6),(x-4,y),(x-12,y+6),(x-10,y));
            p.Shape(ink,(x-5,y-4),(x-2,y-10),(x+3,y-9),(x+6,y-4));
            p.Shape(0xF79839,(x-4,y-4),(x-2,y-9),(x+2,y-8),(x+4,y-4));
            p.Oval(x+2,y,10,7,ink);p.Oval(x+2,y,9,6,0xDE593B);
            p.Oval(x+3,y-1,8,5,0xFF9D3A);p.Oval(x+3,y+3,6,2,0xFFDE91);
            p.Rect(x-2,y-5,2,10,0xFFF9E6);p.Rect(x-3,y-3,1,6,0xFFE6A5);
            p.Rect(x+1,y-5,4,1,0xFFDD87);p.Oval(x+6,y-1,2,2,ink);p.Rect(x+5,y-2,2,1,gleam);
            p.Stroke(x-2,y+2,x+2,y,0xB94B3B);p.Stroke(x-2,y+3,x+2,y+1,0xF58A3E);
            p.Rect(x+9,y+2,2,1,ink);
            foreach(var (a,b) in new[]{(-10,-10),(10,-9),(-5,10)})p.Oval(x+a,y+b,1,1,0x9FE5FB);
        }
        else
        {
            int dy=state==0?0:6;
            p.Oval(x,y+5,13,3,0x87DBEB);p.Oval(x,y+5,11,2,0x506F95);
            p.Rect(x-1,y-10+dy,3,10,ink);p.Rect(x,y-9+dy,1,7,0xFFEBC4);
            p.Oval(x,y+dy,5,6,ink);p.Oval(x,y+dy,4,5,0xF44840);
            p.Rect(x-3,y+dy,7,4,0xFFF3CA);p.Rect(x-2,y-4+dy,2,3,0xFFAD75);
            p.Rect(x-8,y+5,17,1,0xB8F4FF);p.Rect(x-4,y+7,9,1,0x609ACC);
            if(state==1)
            {
                p.Rect(x-8,y-4,2,4,gleam);p.Rect(x+8,y-2,2,3,gleam);
                p.Rect(x-1,y-14,3,6,0xFFEA82);p.Rect(x-1,y-7,3,2,0xFFEA82);
            }
        }
        return FoxScene(p.Image());
    }

    Image DigTile(bool grass,int seed)
    {
        if(VanillaArt)return VanillaTile(grass,seed);
        int n=grass?30:40;
        var p=new Pixels(n,n);
        var rng=new Random(seed+81);
        uint shadow=grass?0x285248u:0x784132u, mid=grass?0x52884Cu:0xBF774Cu;
        uint lit=grass?0x96C960u:0xFFBE70u, dark=grass?0x406F47u:0x975034u;
        p.Rect(0,0,n,n,shadow);p.Rect(1,1,n-2,n-4,mid);
        p.Rect(1,1,n-2,2,lit);p.Rect(1,2,1,n-6,lit);p.Rect(2,n-4,n-3,1,dark);
        for(int i=0;i<22;i++)
        {
            int x=rng.Next(3,n-6),y=rng.Next(4,n-6);
            p.Rect(x,y,rng.Next(1,5),1,i%3==0?dark:Pixels.Mix(mid,lit,.48));
            if(i%4==0)p.Rect(x+1,y+1,2,1,dark);
        }
        if(grass)
        {
            for(int i=0;i<3;i++)
            {
                int x=rng.Next(6,24),y=rng.Next(11,24);
                p.Stroke(x-3,y-3,x,y,dark);p.Stroke(x,y,x+2,y-4,lit);
                p.Rect(x-1,y-5,1,4,0xB5DB72);
                if(seed%4==1&&i==1){p.Rect(x-3,y-6,5,2,0xFFEADC);p.Rect(x-1,y-7,1,4,0xFFCF5D);}
            }
        }
        else
        {
            p.Oval(19,22,10,6,dark);
            p.Shape(0x82422F,(9,22),(14,14),(25,12),(30,19),(26,24),(16,25));
            p.Shape(0xEEB16F,(10,21),(15,14),(24,13),(29,18),(26,23),(15,24));
            p.Shape(0xFFD590,(10,21),(15,14),(24,13),(19,19));
            p.Stroke(19,19,23,22,0xC18759);p.Rect(25,26,4,2,0xFFCA80);p.Rect(12,28,5,1,lit);
        }
        return FoxScene(p.Image());
    }

    Image DigFind(int id,int size)
    {
        if(VanillaArt)return VanillaFind(id,size);
        int n=size/2, c=n/2;
        var p=new Pixels(n,n);
        const uint ink=0x241C37, gold=0xFFB343, sun=0xFFF7AB, wood=0xB46038, sea=0x6BFFDE;
        if(id==12)
        {
            if(n>=32)DrawRoomObject(p,12,c-16,c-19);
            else
            {
                p.Rect(1,7,24,16,ink);p.Rect(3,5,20,5,ink);
                p.Rect(2,8,22,13,wood);p.Rect(4,6,18,5,0xED8B46);
                p.Rect(2,12,22,2,ink);p.Rect(3,14,20,1,gold);
                foreach(int u in new[]{4,19}){p.Rect(u,7,3,14,ink);p.Rect(u+1,7,1,13,gold);}
                p.Rect(10,11,6,6,ink);p.Rect(11,12,4,4,gold);p.Rect(12,13,2,2,ink);
            }
            return FoxScene(p.Image());
        }
        switch(id)
        {
            case 20:
                p.Oval(c,c,9,13,ink);
                for(int j=0;j<5;j++)
                {
                    int span=3+Math.Min(j,4-j);
                    for(int i=0;i<span;i++){
                        int x=c+4*i-(span-1)*2,y=c+10-j*5;
                        p.Oval(x,y,2,3,ink);p.Oval(x,y-1,2,2,wood);
                        p.Rect(x-1,y-2,3,1,j%2==0?gold:0xEC9656u);
                    }
                }
                p.Stroke(c,c-10,c+2,c-14,0xECAA62);break;
            case 21:
                p.Oval(c,c,13,13,ink);p.Oval(c,c,12,12,0x675478);p.Oval(c,c,10,10,0xC8A6EF);
                p.Oval(c,c,9,9,0x452661);
                for(int i=0;i<9;i++){
                    double a=i*Math.PI*2/9;
                    int x=c+(int)(8*Math.Cos(a)),y=c+(int)(8*Math.Sin(a));
                    p.Shape(0x9156CD,(x-3,y),(x,y-4),(x+3,y),(x,y+4));
                    p.Shape(0xE98FFF,(x-3,y),(x,y-4),(x,y+1));p.Rect(x-1,y-2,1,2,0xFFF6FF);
                }
                p.Rect(c-3,c,7,1,sun);p.Rect(c,c-3,1,7,sun);break;
            case 22:
                p.Shape(ink,(4,28),(7,15),(16,6),(29,2),(27,15),(16,25));
                p.Shape(0x2F94C6,(5,26),(8,15),(16,7),(28,3),(26,14),(15,24));
                p.Shape(0xABF4FF,(6,25),(8,15),(16,7),(28,3));
                p.Stroke(3,29,25,6,0xFFFDE9);
                for(int i=0;i<4;i++){p.Stroke(9+i*4,21-i*4,10+i*4,16-i*4,0x6399D7);p.Stroke(10+i*4,23-i*4,15+i*4,22-i*4,ink);}break;
            case 23:
                for(int j=-3;j<=3;j++)p.Stroke(6+j,26,22+j,10,ink);
                for(int j=-1;j<=1;j++)p.Stroke(6+j,26,22+j,10,j==1?wood:gold);
                p.Stroke(7,24,12,29,gold);p.Stroke(11,20,15,24,gold);
                p.Oval(21,10,8,8,ink);p.Oval(21,10,7,7,wood);p.Oval(21,9,6,6,gold);
                p.Oval(21,9,4,4,ink);p.Rect(18,3,5,1,sun);p.Rect(15,7,1,5,sun);break;
            case 24:
                p.Shape(ink,(2,21),(11,6),(23,4),(30,15),(25,26),(10,28));
                p.Shape(0x4C3549,(4,21),(12,7),(22,5),(28,15),(24,25),(11,26));
                p.Shape(0x896078,(6,18),(13,7),(22,6),(18,13));
                p.Stroke(11,9,16,16,gold);p.Stroke(16,16,13,25,0xFF5732);
                p.Stroke(16,16,24,13,0xFF9134);p.Rect(15,14,3,3,sun);p.Rect(7,21,3,1,gold);break;
            case 25:
                p.Oval(16,16,13,13,ink);p.Oval(16,16,12,12,0x146762);p.Oval(15,15,10,10,0x27B499);
                p.Oval(16,16,9,9,0xBCE866);p.Oval(16,16,5,9,0x478352);
                p.Oval(16,16,3,8,ink);p.Rect(10,9,5,3,sea);p.Rect(12,10,3,2,0xFFFFFF);
                p.Rect(21,21,3,2,sun);break;
            case 27:
                p.Rect(c-11,c-10,22,25,ink);p.Rect(c-10,c-9,20,23,0x266674);
                p.Rect(c-8,c-8,16,20,0x183E54);p.Rect(c-9,c-15,18,6,ink);
                p.Rect(c-8,c-14,16,4,wood);p.Rect(c-7,c-14,13,1,gold);p.Rect(c-9,c-7,1,9,sea);
                foreach(var (x,y) in new[]{(-3,-3),(4,5),(-4,8)}){
                    p.Glow(c+x,c+y,6,gold,.78);p.Rect(c+x-1,c+y,3,2,sun);p.Rect(c+x,c+y-1,1,4,sun);
                }break;
        }
        return FoxScene(p.Image());
    }
}
