using System.Windows.Media.Imaging;

namespace LauncherLab;

internal static class FoxAccessories
{
    internal static bool Contains(int id) => id is 4 or 5 or 6 or >=16 and <=19 or >=32 and <=39;
    static readonly Dictionary<(int Id,int Size,bool Hidden),BitmapSource> cache = new();

    internal static BitmapSource Icon(int id,int size,bool hidden = false)
    {
        if (cache.TryGetValue((id,size,hidden), out var icon)) return icon;
        var pixels = new Pixels(size,size);
        int scale = size / 32;
        const uint ink=0x332333, teal=0x268F98, mint=0x83E2CD, pine=0x205562, gold=0xF5AE42,
            amber=0xB76A37, ivory=0xFFF1B9, red=0xBF4354, rose=0xF07874, wine=0x85394B,
            violet=0x78509E, lilac=0xBB92D7, plum=0x523B73;
        void Face(uint color,params (int X,int Y)[] corners) =>
            pixels.Shape(color,corners.Select(pt=>(pt.X*scale,pt.Y*scale)).ToArray());
        void Bar(int x,int y,int w,int h,uint color) => pixels.Rect(x*scale,y*scale,w*scale,h*scale,color);
        void Seam(int x,int y,int endX,int endY,uint color) =>
            pixels.Stroke(x*scale,y*scale,endX*scale,endY*scale,color);
        void Jewel(int x,int y,uint rim,uint body,uint shine)
        {
            Face(rim,(x,y-3),(x+3,y),(x,y+4),(x-3,y));
            Face(body,(x,y-2),(x+2,y),(x,y+2),(x-2,y));
            Bar(x-1,y-1,1,1,shine);
        }

        switch(id)
        {
            case 4: // Wool beanie, turned-up brim
                Face(wine,(4,22),(6,15),(10,9),(17,6),(21,7),(25,14),(27,22));
                Face(red,(5,21),(8,15),(12,10),(17,8),(20,9),(23,19));
                for(int x=9;x<=19;x+=5) Seam(x,19,15+(x-9)/2,10,rose);
                Face(0xBE916F,(3,21),(12,19),(25,18),(28,19),(28,24),(16,27),(4,27));
                Face(ivory,(4,22),(13,20),(26,19),(26,22),(14,25),(4,25));
                for(int x=7;x<26;x+=4) Seam(x,22-(x-7)/9,x,24-(x-7)/9,0xDBAD88);
                Face(0xE2B78F,(15,6),(17,3),(20,2),(23,4),(24,7),(21,10),(17,9));
                Bar(17,4,4,3,ivory); break;
            case 5: // Overlapping scarf ends, striped woven hem
                Face(pine,(14,12),(21,12),(22,18),(28,22),(25,26),(19,23),(15,19));
                Face(teal,(10,13),(18,13),(16,20),(18,26),(11,28),(8,22));
                Face(mint,(10,23),(17,21),(17,23),(10,25));
                for(int x=11;x<19;x+=2) Bar(x,26-(x-11)/4,1,3,pine);
                Face(pine,(3,8),(9,5),(21,4),(28,7),(27,14),(20,18),(10,19),(4,16));
                Face(teal,(4,9),(13,9),(24,6),(27,8),(25,13),(16,16),(6,16));
                Face(mint,(4,9),(9,6),(19,5),(23,5),(16,8),(8,10));
                Seam(8,14,22,10,0x55C6B9);Seam(11,17,21,14,0x388795);
                if(scale==2) for(int x=16;x<45;x+=4) pixels.Rect(x,25-(x-16)/4,2,1,0x8DE0CB);
                break;
            case 6:
                Face(amber,(3,8),(10,14),(16,4),(22,14),(29,7),(26,26),(6,27));
                Face(gold,(4,9),(10,16),(16,6),(22,16),(28,9),(25,22),(7,23));
                Face(ivory,(7,21),(25,19),(25,21),(7,24));Seam(15,9,13,14,ivory);
                Jewel(16,18,amber,teal,mint);break;
            case 16:
                Face(pine,(2,17),(7,12),(15,10),(24,11),(30,14),(27,20),(17,23),(7,21));
                Face(0x669458,(3,16),(10,14),(15,16),(22,12),(28,13),(25,18),(17,20),(7,19));
                for(int i=0;i<5;i++){
                    int x=5+i*5,y=15+(i==2?4:i==1||i==3?2:0);
                    uint petal=i%2==0?rose:ivory;
                    Bar(x-2,y-2,4,4,red);Bar(x-3,y-1,6,2,petal);Bar(x-1,y-3,2,6,petal);Bar(x-1,y-1,2,2,gold);
                }break;
            case 17:
                Face(ink,(2,11),(10,10),(15,12),(18,12),(22,10),(30,11),(29,15),(27,21),(21,22),(18,20),(16,15),(14,16),(12,21),(6,22),(3,19));
                for(int x=4;x<=19;x+=15){
                    Face(0x33557A,(x,13),(x+9,13),(x+7,19),(x+2,20));
                    Face(0x6199B2,(x,13),(x+7,13),(x+2,18));
                    Seam(x+2,15,x+4,13,0xBCE7E5);
                }break;
            case 18:
                Face(plum,(7,22),(13,10),(18,5),(26,4),(22,10),(19,11),(24,22),(29,23),(28,26),(8,28),(2,25));
                Face(violet,(8,22),(15,10),(23,6),(18,11),(21,20));Seam(11,18,15,12,lilac);
                Face(gold,(8,21),(22,18),(23,21),(7,24));Jewel(16,21,amber,teal,mint);
                Seam(5,25,24,23,lilac);Bar(24,5,1,4,ivory);break;
            case 19:
                Face(pine,(3,23),(3,13),(6,8),(11,5),(20,4),(26,7),(29,12),(29,23),(26,22),(26,14),(23,10),(19,8),(12,9),(8,12),(6,17),(6,23));
                Seam(10,7,20,5,mint);
                foreach(int x in new[]{3,21}){
                    Face(pine,(x,17),(x+4,15),(x+7,17),(x+7,26),(x+3,28),(x,25));
                    Bar(x+1,18,4,7,teal);Bar(x+1,18,2,5,mint);Seam(x+3,25,x+5,24,0x5494A0);
                }break;
            case 32:
                Bar(10,5,12,4,ink);Bar(12,6,8,2,amber);
                Face(0x864632,(5,10),(22,7),(27,10),(27,25),(10,28),(5,25));
                Face(0xB66840,(6,11),(23,8),(23,24),(9,26));
                Face(0xDB8A52,(5,10),(23,8),(23,15),(19,18),(8,19),(5,16));
                Seam(8,17,21,15,0xF9BA73);Bar(13,15,4,5,amber);Bar(14,15,2,3,ivory);
                Face(0x995037,(9,20),(20,18),(20,22),(10,24));Seam(10,20,17,19,0xF5A866);break;
            case 33:
                foreach(int side in new[]{-1,1}){
                    int X(int x)=>16+side*x;
                    Face(0x83ACBF,(X(0),25),(X(1),15),(X(13),5),(X(12),14),(X(9),16),(X(11),16),(X(7),21),(X(7),23));
                    Face(0xDAEDEB,(X(1),22),(X(3),15),(X(12),7),(X(10),13),(X(5),18),(X(8),17));
                    Seam(X(3),16,X(10),10,0xFFFAE3);
                }break;
            case 37:
                Face(plum,(3,10),(8,7),(23,6),(28,9),(28,14),(24,17),(25,23),(22,27),(20,19),(18,26),(15,24),(17,17),(8,17),(3,15));
                Face(violet,(4,10),(11,8),(23,7),(26,9),(21,12),(8,14),(4,13));
                Seam(6,11,20,8,lilac);Seam(18,23,20,17,lilac);Jewel(22,14,amber,gold,ivory);break;
            case 34:
                const uint mid=red, light=rose;
                Face(mid,(3,9),(7,7),(16,13),(25,7),(29,9),(28,21),(24,22),(19,19),(23,25),(21,27),(15,20),(11,26),(8,24),(12,19),(6,22),(3,20));
                Face(light,(4,9),(7,9),(14,14),(7,12),(5,16));
                Face(light,(18,14),(25,9),(27,10),(26,12),(23,12));
                Seam(8,17,13,16,ink);Seam(20,16,25,17,wine);
                Jewel(16,16,amber,gold,ivory);break;
            case 35:
                Bar(13,4,6,6,amber);Bar(15,5,2,3,ink);
                Face(amber,(4,24),(8,19),(9,13),(12,9),(19,8),(23,12),(25,20),(28,23),(27,25),(18,26),(17,28),(14,28),(12,26),(5,26));
                Face(gold,(7,23),(10,18),(11,13),(15,10),(19,10),(21,13),(22,21));
                Seam(12,17,14,12,ivory);Seam(7,24,25,22,ivory);break;
            case 36:
                Face(wine,(9,5),(20,5),(23,12),(29,23),(26,26),(17,28),(4,25),(8,13));
                Face(red,(10,8),(19,7),(22,14),(25,23),(18,25),(7,23));
                Face(rose,(12,9),(15,8),(10,22),(8,22));Seam(8,24,17,26,gold);Seam(18,26,26,23,gold);Jewel(15,7,amber,gold,ivory);break;
            case 38: case 39:
                uint fur=id==38?violet:0xD67843, tip=id==38?0xB5EAEBu:0xFFDDABu;
                Face(id==38?plum:0x9E513F,(2,23),(6,17),(13,15),(19,12),(22,7),(23,10),(29,4),(28,14),(25,21),(19,26),(9,28),(4,27));
                Face(fur,(3,23),(8,18),(17,15),(23,11),(22,18),(18,22),(18,20),(11,24),(11,22),(6,25));
                Face(tip,(17,15),(21,10),(23,8),(23,11),(28,6),(26,15),(22,19),(23,16),(19,19),(20,15));
                Seam(7,20,14,17,id==38?lilac:0xFFB36C);
                if(id==38){Bar(8,8,1,5,ivory);Bar(6,10,5,1,ivory);}break;
        }
        // Keep a single continuous contour around the whole silhouette.
        var colors=new uint[size*size];
        pixels.Image().CopyPixels(colors,size*4,0);
        var finished=new Pixels(size,size);
        for(int y=1;y<size-1;y++)
        for(int x=1;x<size-1;x++){
            int i=y*size+x;
            if(colors[i]!=0)
            {
                uint tone=colors[i]&0xffffff;
                if(colors[i-size]!=colors[i]) tone=Pixels.Mix(tone,0xFFF0CC,.22);
                else if(colors[i+size]!=colors[i]) tone=Pixels.Mix(tone,ink,.24);
                else if(size==64 && colors[i-1]!=colors[i]) tone=Pixels.Mix(tone,ivory,.13);
                finished.Rect(x,y,1,1,hidden?0x67768Au:tone);
            }
            else if(colors[i-1]!=0||colors[i+1]!=0||colors[i-size]!=0||colors[i+size]!=0)
                finished.Rect(x,y,1,1,hidden?0x67768Au:ink);
        }
        return cache[(id,size,hidden)] = finished.Image();
    }
}
