using System.Windows.Media.Imaging;

namespace LauncherLab;

public partial class MainWindow
{
    static BitmapSource VanillaFurniture(int item,bool fireOff,int frame,bool action)
    {
        var p=new Pixels(27,28);
        const uint ink=0x21182D,shade=0x613448,wood=0xAA563D,oak=0xE08A48,
            gold=0xFFCA68,sun=0xFFF4AE,sea=0x72FFE1,blue=0x27659A;
        void R(int x,int y,int w,int h,uint color)=>p.Rect(x,y,w,h,color);
        p.Contact(13,24,item is 5 or 8 or 9 ? 9 : 13,2);
        void Stand(){
            R(11,14,5,10,ink);R(12,15,3,7,wood);R(12,16,1,6,gold);
            R(8,21,11,3,ink);R(6,23,15,2,ink);R(8,23,11,1,oak);R(10,22,7,1,gold);
        }
        switch(item)
        {
            case Hearth:
                R(2,5,23,20,ink);R(3,6,21,17,shade);
                for(int y=7;y<22;y+=3)
                    for(int x=3+(y%2)*2;x<=21;x+=5)R(x,y,Math.Min(4,24-x),2,wood);
                R(0,4,27,4,ink);R(1,5,25,2,wood);R(1,5,25,1,oak);
                R(5,12,17,11,ink);R(7,10,13,3,ink);R(9,9,9,1,ink);
                R(1,22,25,3,ink);R(2,23,23,1,wood);R(7,20,13,2,0x7B3630);R(9,19,9,1,oak);
                if(!fireOff){
                    p.Glow(13,17,10,0xFF592B,.43);
                    for(int k=0;k<3;k++){
                        int x=9+4*k,h=(k==1?7:4)+(frame/2+2*k)%3;
                        for(int i=0;i<h;i++){
                            int w=i<h/2?2:i<h-2?1:0;
                            int u=x+(i>2?(i+frame/3+k)%3/2:0);
                            R(u-w,20-i,2*w+1,1,0xF04C26);
                            if(w>0)R(u-w+1,20-i,2*w-1,1,0xFFAF32);
                            if(i<3)R(u,20-i,1,1,sun);
                        }
                    }
                    R(8,15-frame%4,1,1,gold);R(18,13-frame%3,1,1,gold);R(8,23,11,1,oak);
                }
                break;
            case Aquarium:
                R(1,4,25,21,ink);R(2,5,23,1,oak);R(2,22,23,2,wood);R(2,22,23,1,oak);
                for(int y=7;y<21;y++)R(3,y,21,1,Pixels.Mix(0x24B8C6,0x142A58,(y-7)/14d));
                R(3,7,21,1,sea);R(4,8,1,4,0xB0F6FF);R(3,20,21,1,gold);
                foreach(int u in new[]{5,7,20,22}){
                    int h=u%4+3;
                    R(u,20-h,1,h,0x4BC495);R(u-1,21-h,1,2,0x76E989);
                }
                for(int i=0;i<2;i++){
                    double angle=frame*.14+i*Math.PI;
                    int x=13+(int)((action?2:5)*Math.Sin(angle)),y=(action?9:10)+4*i;
                    int d=Math.Cos(angle)>0?1:-1;
                    uint fish=i==0?0xFF893Eu:0xFFDC61u;
                    R(x-2,y,5,2,fish);R(x-1,y-1,3,1,fish);R(x-3*d,y-1,1,3,fish);
                    R(x+d,y,1,1,ink);R(x-1,y+1,2,1,sun);R(7+12*i,16-(frame/2+3*i)%8,1,1,sea);
                    if(action)R(11+i*5,8+frame%3,1,1,gold);
                }break;
            case Bookcase:
                R(2,2,23,23,ink);R(3,3,21,21,wood);
                for(int row=0;row<2;row++){
                    int y=4+10*row;
                    R(4,y,19,9,ink);
                    for(int i=0;i<6;i++){
                        int x=5+i*3,h=5+(i+row)%3+(action&&i==2?2:0);
                        uint color=((i+row)%4) switch{0=>0xE8544Au,1=>0x4DB6A3u,2=>0xD88B38u,_=>0x8679CFu};
                        R(x,y+9-h,2,h,color);R(x,y+10-h,2,1,sun);
                    }
                    R(4,y+9,19,1,oak);
                }break;
            case 4:
                R(5,4,17,20,ink);R(6,5,15,14,0xA3334A);R(7,6,13,8,0xD44B50);
                R(8,6,11,1,0xFF966E);R(10,9,1,1,shade);R(16,9,1,1,shade);
                R(3,14,21,8,ink);R(5,15,17,6,0xA93345);R(7,15,13,2,0xFC795C);
                foreach(int x in new[]{5,21}){p.Oval(x,14,3,3,ink);p.Oval(x,14,2,2,0xEF6857);R(x-1,13,2,1,gold);}
                R(8,22,11,2,0x382334);break;
            case 5:
                Stand();R(3,6,21,11,ink);
                foreach(int x in new[]{4,14}){
                    R(x,7,9,9,0xFFE2A0);R(x+1,7,7,1,0xFFFAE3);
                    for(int i=0;i<3;i++)R(x+1,9+2*i,6-i%2,1,wood);
                }
                R(2,16,23,2,wood);R(3,16,21,1,gold);R(16,14,2,5,0xC93648);break;
            case 6:
                foreach(int x in new[]{5,13,21}){
                    p.Stroke(13,13,x,24,ink);p.Stroke(14,13,x+1,24,oak);
                }
                for(int i=0;i<20;i++){
                    int y=15-i/2,w=2+i/7;
                    R(i+3,y-w,1,2*w+1,ink);R(i+3,y-w+1,1,2*w-1,i%7==0?gold:wood);
                    R(i+3,y-w+1,1,1,gold);
                }
                p.Oval(22,6,2,4,ink);R(22,3,1,7,sea);break;
            case 7:
                R(3,17,21,8,ink);R(4,18,19,5,wood);R(4,18,19,1,oak);
                R(9,20,9,2,shade);R(11,20,5,1,gold);R(18,9,3,8,ink);R(19,10,1,6,gold);
                p.Shape(gold,(7,2),(20,8),(20,11),(7,15));p.Oval(7,8,5,7,ink);
                p.Oval(7,8,4,6,gold);p.Oval(7,8,3,5,wood);p.Oval(8,9,2,3,shade);break;
            case 8:
                Stand();
                R(12,4,3,10,sea);R(13,3,1,9,0xFFFFFF);
                foreach(int x in new[]{6,20}){p.Stroke(13,10,x,5,sea);R(x,6,1,5,sea);}
                p.Shape(blue,(2,13),(25,13),(20,18),(7,18));R(2,13,23,1,sea);R(6,16,15,1,0x7AC8CE);break;
            case 9:
                Stand();p.Oval(13,10,9,9,ink);p.Oval(13,10,8,8,gold);p.Oval(13,10,7,7,blue);
                p.Oval(11,8,4,3,0xA2D465);R(11,9,4,6,0x76AD65);R(16,6,3,4,0x83C655);
                p.Stroke(4,14,22,6,gold);break;
        }
        if(action&&item>=4){R(4,4,3,1,sun);R(5,3,1,3,sun);R(23,9,1,1,gold);}
        return p.Image();
    }
}
