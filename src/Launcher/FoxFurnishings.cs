namespace LauncherLab;

public partial class MainWindow
{
    static void DrawRoomObject(Pixels p,int id,int left,int top)
    {
        const uint ink=0x251B32, dark=0x55293B, walnut=0x934135, oak=0xC96539,
            honey=0xF09C4D, gold=0xFFCA64, ivory=0xFFF0BC;
        void R(int x,int y,int w,int h,uint color)=>p.Rect(left+x,top+y,w,h,color);
        void Disc(int x,int y,int r,uint color)=>p.Oval(left+x,top+y,r,r,color);
        switch(id)
        {
            case 0:
            case 7:
                R(14,9,3,13,ink);R(15,9,1,13,0x93BA4B);
                if(id==0)
                {
                    p.Shape(ink,(5+left,11+top),(14+left,13+top),(16+left,18+top),(8+left,17+top));
                    R(8,13,5,2,0x9FD454);R(11,15,4,2,0x448F46);
                    R(17,12,7,5,ink);R(20,11,6,3,ink);R(18,13,6,2,0x9FD454);R(17,15,4,2,0x448F46);
                    foreach(var (a,b) in new[]{(12,6),(15,4),(19,5),(18,9),(14,9)})Disc(a,b,4,ink);
                    foreach(var (a,b) in new[]{(12,6),(15,4),(19,5),(18,9),(14,9)}){
                        Disc(a,b,3,0xDB374D);R(a-1,b-2,3,1,0xFF9890);
                    }
                    Disc(16,7,3,0xA72D3D);Disc(16,7,2,gold);R(15,6,2,1,ivory);
                }
                else
                {
                    R(11,5,10,16,ink);R(5,9,6,7,ink);R(21,8,6,8,ink);
                    R(12,6,8,13,0x31765B);R(13,6,3,12,0x88BC4C);
                    R(6,10,3,5,0x76B74B);R(7,13,6,3,0x478C49);R(21,13,5,2,0x478C49);R(23,9,3,5,0x88BC4C);
                    for(int i=0;i<4;i++){R(13,7+i*3,1,1,ivory);R(17,8+i*3,1,1,gold);}
                    Disc(17,5,3,0xA8364A);R(15,3,5,2,0xFF7C7A);R(16,4,2,2,gold);
                }
                R(6,18,20,5,ink);R(8,22,16,5,ink);R(10,27,12,3,ink);
                R(7,19,18,3,oak);R(8,19,14,1,gold);R(9,23,14,3,walnut);R(11,26,10,3,dark);
                R(11,23,6,3,oak);R(12,26,4,2,walnut);break;
            case 1:
                for(int x=1;x<31;x++){
                    int y=7+Math.Min(x,31-x)/2;
                    R(x,y,1,2,ink);R(x,y,1,1,oak);
                }
                for(int x=4;x<31;x+=6){
                    int y=7+Math.Min(x,31-x)/2;
                    R(x-1,y,3,4,ink);Disc(x,y+5,3,ink);Disc(x,y+5,2,x%4==0?0x55D4B5u:0xFA7555u);
                    R(x-1,y+4,2,2,ivory);
                }break;
            case 2:
                for(int j=0;j<4;j++){
                    int x=3+j*7,y=7-j*2+j%2*4;
                    uint hue=j switch{0=>0xE96056u,1=>0x36ACA5u,2=>0x8B6ACFu,_=>0x6EAB4Du};
                    R(x,y,7,29-y,ink);R(x+1,y+1,5,26-y,hue);
                    R(x+1,y+1,1,26-y,Pixels.Mix(hue,ivory,.42));
                    R(x+1,y+3,5,1,gold);R(x+1,24,5,1,gold);R(x+2,14,3,5,ink);R(x+2,15,3,3,ivory);
                }break;
            case 3:
                foreach(var (a,b) in new[]{(7,12),(23,10),(15,3)})
                {
                    p.Shape(ink,(left+a-5,top+b+5),(left+a,top+b-1),(left+a+5,top+b+4),(left+a+4,top+26),(left+a-4,top+26));
                    R(a-3,b+5,7,20-b,0x4556B2);R(a-2,b+3,4,17-b,0x28B4D3);R(a-2,b+4,2,12-b/2,0x9BFFFF);R(a,b+2,1,4,ivory);
                }
                R(3,24,26,4,ink);R(6,27,20,3,ink);
                for(int x=5;x<27;x+=4)R(x,23+x%3,4,3,x%3==0?0xC677D9u:0x775ABFu);
                R(23,3,1,5,ivory);R(21,5,5,1,ivory);break;
            case 8: // Pendulum clock
                R(9,11,14,18,ink);R(10,12,12,16,walnut);R(12,14,8,13,dark);
                R(15,18,2,7,honey);Disc(16,24,3,ink);Disc(16,24,2,gold);R(15,23,2,1,ivory);
                R(7,28,18,3,ink);R(8,28,16,1,honey);R(9,29,14,1,walnut);
                Disc(16,11,11,ink);Disc(16,11,10,walnut);Disc(16,11,9,honey);
                Disc(16,11,8,dark);Disc(16,11,7,ivory);
                for(int i=0;i<12;i++)
                {
                    double angle=i*Math.PI/6;
                    R(16+(int)Math.Round(6*Math.Cos(angle)),11+(int)Math.Round(6*Math.Sin(angle)),1,1,dark);
                }
                R(16,7,1,5,ink);p.Stroke(left+16,top+11,left+20,top+13,ink);
                R(16,11,1,1,oak);R(11,3,4,1,gold);break;
            case 9:
                Disc(16,19,11,ink);Disc(16,19,9,0x65B2D3);Disc(16,20,8,0x603DA6);
                R(11,5,10,9,ink);R(13,5,6,8,0x9BE6DA);R(10,3,12,4,ink);R(11,3,10,2,oak);
                R(11,7,10,2,0xDBFCFF);R(8,16,17,3,0xBE70EF);R(10,16,13,1,0xFFD4FF);
                R(9,14,2,7,0xC4F9FF);R(14,23,6,2,0x8C47CE);R(24,7,5,1,ivory);R(26,5,1,5,ivory);break;
            case 10:
                for(int i=0;i<3;i++){
                    int x=6+i*10,y=i==1?11:17;
                    R(x-4,y,9,29-y,ink);R(x-3,y+1,7,26-y,honey);R(x-2,y+1,4,26-y,ivory);
                    R(x-1,y,2,5,0xFFFCDA);R(x,y-4,1,5,ink);
                    Disc(x,y-5,3,0xEF5726);R(x-1,y-9,2,6,gold);R(x,y-6,1,3,ivory);
                }break;
            case 11:
                for(int i=0;i<3;i++){
                    int x=2+i*9,y=i==1?4:7;
                    R(x,y,10,21,ink);R(x+1,y+1,8,19,i==1?0xEDB565u:ivory);
                    R(x+1,y+5+3*(i%2),8,5,0x78BA72);R(x+2,y+7+3*(i%2),4,2,0x4C8D61);
                }
                p.Stroke(left+5,top+20,left+23,top+11,0x367EAB);
                p.Stroke(left+20,top+17,left+25,top+22,0xCA3548);p.Stroke(left+20,top+22,left+25,top+17,0xCA3548);break;
            case 12: // Brass-bound chest
                R(1,12,30,18,ink);R(3,9,26,5,ink);R(5,8,22,2,ink);
                R(2,13,28,15,walnut);R(4,10,24,8,oak);R(5,10,22,1,honey);
                R(2,13,28,2,oak);R(2,18,28,2,ink);R(3,20,26,1,honey);
                R(3,24,26,1,dark);R(6,22,6,1,oak);R(18,26,7,1,oak);
                foreach(int u in new[]{4,24})
                {
                    R(u,11,4,17,ink);R(u+1,11,2,16,honey);R(u+1,12,1,14,gold);
                    R(u,18,4,2,ink);R(u+1,21,2,1,ivory);
                }
                R(12,16,8,8,ink);R(13,17,6,6,gold);R(14,17,4,1,ivory);
                R(15,19,2,3,dark);R(13,22,6,1,oak);break;
            case 13:
                R(10,16,12,13,ink);R(12,17,8,10,0xE0A367);R(13,20,4,7,ivory);
                Disc(16,14,12,ink);R(3,12,27,7,ink);Disc(16,14,10,0xC03847);
                R(5,12,23,6,0xE9504D);R(4,17,24,3,ink);R(7,18,18,1,oak);
                Disc(11,9,3,ivory);Disc(21,13,2,ivory);R(14,4,6,2,0xFF8A76);break;
            case 14: // Portable radio with telescoping aerial and tuning dial
                p.Stroke(left+20,top+12,left+29,top+1,ink);
                p.Stroke(left+21,top+12,left+30,top+1,0xFBE6CA);
                R(29,0,2,2,honey);R(6,7,17,6,ink);R(8,9,13,4,0x552F39);
                R(7,7,15,1,0xD18B54);R(9,9,11,3,ink);
                R(4,28,5,3,ink);R(23,28,5,3,ink);
                R(1,13,30,15,ink);R(2,12,28,17,ink);
                R(2,14,28,13,walnut);R(3,13,26,14,oak);R(3,13,26,1,honey);
                R(3,14,1,11,gold);R(4,26,25,1,walnut);
                Disc(10,20,6,dark);Disc(10,20,5,0xF2B563);Disc(10,20,4,ink);
                for(int y=-3;y<=3;y+=2)R(7+Math.Abs(y)/2,20+y,7-Math.Abs(y)/2*2,1,0x57506A);
                R(18,15,10,5,ink);R(19,16,8,3,0x238495);R(19,16,8,1,0xADF4DA);
                for(int x=19;x<27;x+=2)R(x,18,1,1,ivory);
                R(23,16,1,3,0xFFAF52);
                foreach(int x in new[]{20,25}){Disc(x,23,2,ink);Disc(x,23,1,honey);R(x,22,1,1,ivory);}
                break;
            case 15:
                for(int y=3;y<=27;y++)for(int x=3;x<=27;x++){
                    int outer=(x-15)*(x-15)+(y-15)*(y-15),inner=(x-21)*(x-21)+(y-11)*(y-11);
                    if(outer<=151 && inner>107)R(x,y,1,1,outer>129||inner<127?ink:outer>98?honey:ivory);
                }
                R(22,5,1,9,gold);R(18,9,9,1,gold);R(21,8,3,3,ivory);break;
            case 20:
                for(int x=3;x<31;x+=3)R(x,6,1,21,ivory);
                R(1,8,30,17,ink);R(2,9,28,15,0xA73148);R(4,11,24,11,gold);R(5,12,22,9,walnut);
                for(int i=-4;i<=4;i++)R(12+Math.Abs(i),16+i,9-2*Math.Abs(i),1,gold);
                R(15,15,3,3,ivory);break;
            case 21: // Lantern
                R(13,1,6,7,ink);R(14,2,4,4,oak);R(15,3,2,2,dark);
                R(9,6,14,3,ink);R(10,6,12,1,honey);R(6,9,20,18,ink);
                R(7,10,18,15,walnut);R(9,11,14,13,0xFF8A28);R(11,12,10,12,gold);
                R(13,14,6,10,0xFFF5B2);R(15,13,2,10,0xFFFEDE);
                R(5,9,22,3,dark);R(6,9,20,1,honey);R(10,10,12,1,oak);
                R(7,12,1,13,honey);R(23,12,1,13,honey);R(8,25,16,1,oak);
                R(5,26,22,3,ink);R(6,26,20,1,honey);R(9,27,14,1,walnut);R(11,29,10,1,dark);break;
        }
    }

    static void DrawFurnishing(Pixels p,int item)
    {
        const uint ink=0x241D35, shadow=0x513047, wood=0xA04D38, oak=0xD87B42,
            gold=0xFBB450, sun=0xFFEB99, blue=0x285786, water=0x47D5D5;
        void R(int x,int y,int w,int h,uint c)=>p.Rect(x,y,w,h,c);
        void Pedestal()
        {
            R(23,31,8,16,ink);R(24,32,6,13,wood);R(25,34,2,10,oak);
            R(21,36,12,3,ink);R(22,36,10,1,gold);
            p.Shape(ink,(19,43),(35,43),(43,49),(11,49));
            R(12,48,30,2,ink);R(15,47,24,1,oak);R(19,45,16,2,wood);R(21,44,12,1,gold);
        }
        switch(item)
        {
            case 4:
                foreach(int x in new[]{10,39}){R(x,41,5,9,ink);R(x+1,43,3,5,wood);R(x+1,46,2,1,gold);}
                R(9,8,36,35,ink);R(12,5,30,7,ink);R(11,9,32,27,0x8B3045);
                R(13,7,28,19,0xDE5255);R(15,7,24,2,0xFF9264);
                R(16,11,22,16,0xA7394D);R(17,12,20,14,0xC84454);
                foreach(int x in new[]{21,32}){R(x,17,2,2,shadow);R(x,19,2,1,0xFC7764);}
                R(6,32,42,12,ink);R(8,35,38,7,0x8D2E41);R(10,41,34,1,gold);
                R(13,29,28,10,ink);R(14,30,26,8,0xBE3E4F);R(15,30,24,4,0xEA6558);R(16,30,22,1,0xFFAC7B);
                foreach(int x in new[]{4,37}){
                    R(x,26,13,14,ink);p.Oval(x+6,26,6,5,ink);R(x+1,26,11,12,0xA7374B);
                    p.Oval(x+6,26,5,4,0xEB6057);R(x+3,23,6,1,0xFFAE78);R(x+5,26,3,2,0xAC364C);
                }break;
            case 5:
                Pedestal();
                R(6,14,42,19,ink);R(7,15,40,16,wood);
                foreach(int x in new[]{8,27}){
                    R(x,10,19,20,ink);R(x+1,11,17,18,0xDE9758);R(x+2,10,15,17,0xFFE9B2);
                    R(x+3,11,12,1,0xFFFFE1);R(x+4,15,10,1,wood);
                    for(int i=0;i<4;i++)R(x+4,18+i*2,10-(i+x)%4,1,0xB07954);
                }
                R(26,12,1,17,wood);R(4,30,46,4,ink);R(5,30,44,1,gold);R(6,31,42,1,wood);
                R(31,25,3,10,0xB92C46);break;
            case 6:
                foreach(int x in new[]{10,27,44}){
                    for(int i=-2;i<=2;i++)p.Stroke(27+i,25,x+i,48,ink);
                    p.Stroke(27,26,x,47,oak);p.Stroke(28,26,x+1,47,gold);R(x-2,47,5,3,ink);
                }
                p.Oval(27,26,5,5,ink);p.Oval(27,26,3,3,oak);
                for(int i=0;i<42;i++){
                    int y=30-i/2,w=i<9?3:i<23?5:7;
                    bool band=i is 0 or 1 or 8 or 9 or 22 or 23 or >=38;
                    R(5+i,y-w,1,2*w+1,ink); R(5+i,y-w+1,1,2*w-1,band?gold:wood);
                    R(5+i,y-w+2,1,2,band?sun:oak);R(5+i,y+2,1,w-2,band?oak:shadow);
                }
                p.Oval(46,10,3,7,ink);p.Oval(46,10,2,5,blue);R(46,6,1,5,water);break;
            case 7:
                R(6,35,42,14,ink);R(8,37,38,10,wood);R(10,39,34,6,shadow);
                R(11,40,32,4,wood);R(21,40,12,4,ink);R(22,41,10,2,gold);
                R(5,35,44,3,ink);R(6,35,42,1,gold);R(8,47,38,1,oak);
                p.Oval(24,33,15,2,ink);R(19,32,9,1,0xD55750);
                R(37,18,6,17,ink);R(38,19,4,14,oak);R(38,21,1,11,sun);
                p.Shape(ink,(14,3),(37,15),(42,17),(42,24),(31,23),(14,30));
                p.Shape(gold,(14,5),(36,16),(40,18),(40,22),(30,21),(14,27));
                p.Stroke(16,8,35,17,sun);p.Stroke(18,24,33,20,oak);
                p.Oval(15,16,10,13,ink);p.Oval(15,16,9,12,gold);p.Oval(15,16,7,10,wood);
                p.Oval(17,17,5,7,shadow);p.Oval(19,17,3,4,ink);R(8,10,1,8,sun);break;
            case 8:
                Pedestal();
                for(int i=-2;i<=2;i++){
                    int x=27+i*8,h=16-Math.Abs(i)*4;
                    for(int j=0;j<=16;j++){
                        double t=j/16d;
                        int y=26-(int)(4*h*t*(1-t));
                        R((int)(27+(x-27)*t),y,2,3,water);
                        R((int)(27+(x-27)*t),y,1,1,0xCDFFEA);
                    }
                }
                p.Shape(ink,(4,26),(50,26),(40,36),(14,36));
                p.Shape(0x407397,(7,27),(47,27),(39,34),(15,34));R(6,26,42,2,water);R(9,26,34,1,sun);
                R(12,30,30,1,blue);R(16,33,22,1,0x83B9C1);R(26,6,2,20,water);R(26,7,1,12,0xACFFFF);
                break;
            case 9:
                Pedestal();
                p.Oval(27,20,18,18,ink);p.Oval(27,20,17,17,gold);p.Oval(27,20,16,16,shadow);
                p.Oval(27,20,15,15,blue);p.Oval(25,18,13,13,0x348BAA);
                p.Shape(0x8CC979,(14,15),(19,10),(25,9),(28,13),(24,17),(27,19),(23,22),(17,19));
                p.Shape(0x77B164,(23,21),(30,23),(31,26),(26,32),(25,27),(22,25));
                p.Shape(0xA8CA61,(33,12),(37,12),(41,19),(38,24),(34,22),(31,16));
                R(19,11,5,1,sun);p.Stroke(10,29,44,11,ink);p.Stroke(10,28,44,10,gold);break;
        }
    }
}
