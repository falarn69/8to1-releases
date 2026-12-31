using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static void VanillaPine(Pixels p,int x,int bottom,int h,uint color)
    {
        p.Rect(x,bottom-h,1,h,color);
        for(int i=0;i<3;i++){
            int top=bottom-h+i*h/5;
            for(int j=1;j<=h/3;j++){
                int w=j*(i+3)/8;
                p.Rect(x-w,top+j,1+2*w,1,color);
            }
        }
    }

    Image VanillaPond()
    {
        var p=new Pixels(174,63);
        var rng=new Random(76);
        for(int y=0;y<63;y++)
            p.Rect(0,y,174,1,y<28 ? Pixels.Mix(0x65539D,0xFFB36F,y/27d) : Pixels.Mix(0xB0738A,0x183B63,(y-28)/34d));
        p.Glow(124,19,23,0xFFB852,.7);
        p.Oval(124,19,7,7,0xFFF7B6);
        for(int i=0;i<12;i++){
            int x=rng.Next(174),y=rng.Next(4,17);
            p.Rect(x,y,rng.Next(6,19),1,0xFFC09B);p.Rect(x+3,y-1,5,1,0xE5939A);
        }
        p.Shape(0x9E608A,(0,15),(22,18),(43,9),(62,22),(79,16),(101,23),(113,21),(127,27),(148,14),(174,22),(174,29),(0,29));
        p.Shape(0x5F4A78,(0,18),(28,12),(50,22),(68,19),(92,26),(121,28),(154,18),(174,20),(174,29),(0,29));
        for(int x=0;x<174;x+=5){
            if(x<57||x>141)VanillaPine(p,x,29,rng.Next(10,24),0x2B3153);
            else if(x<98||x>130)VanillaPine(p,x,29,rng.Next(4,10),0x453A64);
        }
        p.Rect(0,28,174,1,0x3E345A);
        for(int i=0;i<70;i++){
            int x=rng.Next(174),y=rng.Next(30,63);
            p.Rect(x,y,rng.Next(2,7),1,Math.Abs(x-123)<13?0xFFB271u:0x736D99u);
        }
        for(int i=0;i<12;i++)p.Rect(119+rng.Next(-5,5),30+2*i,rng.Next(2,10),1,i<6?0xFFEB98u:0xFF966Cu);
        for(int x=80;x<=90;x+=5){int y=x==85?6:8;p.Rect(x,y,1,1,0x49355C);p.Rect(x+1,y+1,1,1,0x49355C);p.Rect(x+2,y,1,1,0x49355C);}
        p.Shape(0x242139,(0,44),(58,44),(63,48),(50,52),(39,63),(0,63));
        for(int x=0;x<59;x++){
            p.Rect(x,45,1,rng.Next(4,9),0x4D3245);p.Rect(x,44,1,rng.Next(2,5),0x42724F);
            p.Rect(x,43,1,2,0xA8CF60);
        }
        foreach(int x in new[]{3,7,48,53,56}){
            p.Rect(x,40,1,4,0x78AB57);p.Rect(x-1,40,3,1,0xFF8A71);p.Rect(x,39,1,2,0xFFF1A2);
        }
        for(int i=0;i<6;i++){
            int x=144+rng.Next(29),y=rng.Next(49,62);
            p.Oval(x,y,4,1,0x275659);p.Rect(x-3,y-1,6,1,0x58B6A0);
            if(i%2==0){p.Rect(x-1,y-3,3,2,0xF78288);p.Rect(x,y-4,1,2,0xFFCD84);}
        }
        p.Stroke(41,44,69,23,0x382137);p.Stroke(41,43,69,22,0xFFB46B);
        p.Stroke(69,22,84,17,0x59293D);p.Stroke(84,17,97,19,0x59293D);
        p.Stroke(97,20,97,39,0xFFEACD);
        p.Oval(52,39,3,3,0x261C31);p.Oval(52,39,2,2,0xC56C38);p.Rect(52,38,1,2,0xFFCF70);
        return FoxScene(p.Image());
    }

    Image VanillaMeadow()
    {
        var p=new Pixels(146,52);
        var rng=new Random(81);
        for(int y=0;y<42;y++)p.Rect(0,y,146,1,Pixels.Mix(0x121935,0x49629A,y/42d));
        for(int i=0;i<27;i++)p.Rect(rng.Next(146),rng.Next(1,23),1,1,0x88A2CC);
        p.Sprite(103,9,"ws",[0xD9F4FF,0xA2C8F6],"   ww","  ww"," ww"," ww","wws","wws"," wws    w"," wwwssssw","  wwwwww","    sss");
        p.Shape(0x293A62,(0,21),(31,28),(48,24),(69,31),(94,20),(120,30),(146,19),(146,43),(0,43));
        for(int x=0;x<150;x+=6)VanillaPine(p,x,43,rng.Next(9,17)+(x<19||x>124?10:0),0x142C44);
        p.Rect(0,42,146,10,0x101C36);
        for(int x=0;x<146;x++){
            p.Rect(x,41,1,rng.Next(3,6),0x244D51);p.Rect(x,41,1,2,0x357668);
            if(x%7==1){p.Rect(x,38,1,4,0x55A28D);p.Rect(x-1,38,3,1,0xAEA6EC);p.Rect(x,37,1,2,0xD9DEFF);}
        }
        for(int i=0;i<9;i++){
            int x=rng.Next(146),y=rng.Next(26,39);
            p.Glow(x,y,3,0xE6C54B,.35);p.Rect(x,y,1,1,0xFFFB91);
        }
        return FoxScene(p.Image());
    }

    static Pixels VanillaFirefly()
    {
        var p=new Pixels(18,18);
        p.Glow(9,10,8,0xFFE249,.76);
        p.Sprite(3,3,"#wtgy",[0x251A35,0xF5FFFF,0x76DFED,0xFFAB32,0xFFFF7B],
            "   #     #","    #   #"," ### ### ###","#wwt#####tww#","#ttt#w#w#ttt#",
            " ###ggggg###","    gyyyg","    ywwwy","    gywyg","     ggg");
        return p;
    }

    Image VanillaMarker(int state,int size)
    {
        int n=size/4,x=n/2,y=n/2;
        var p=new Pixels(n,n);
        if(state==2 && n>=15)
            p.Sprite(x-7,y-5,"#owy",[0x241933,0xFF793C,0xFFF4BC,0xFFBF4E],
                "       ###","     ##oo###","#   #yywoyyy#","o# #oyywoow#y#","oo##oyywoo##y#",
                "oooyoyywooyyy#","oo##oyywwwww#","o#  #yyyyyy#","#    ######");
        else if(state==2){
            p.Oval(4,4,3,2,0xF07641);p.Rect(0,3,1,3,0xFFBC4F);p.Rect(5,3,1,1,0x231832);
        }
        else{
            int top=state==0?1:4;
            p.Oval(7,10,6,1,0x80DFEF);p.Oval(7,10,4,1,0x346088);
            p.Sprite(5,top,"#rw",[0x251930,0xFF4837,0xFFF4CC],
                "  #","  #","  w"," ###","#rrr#","#rrr#","#www#"," #w#","  #");
            p.Rect(3,10,9,1,0xBAF7FF);
            if(state==1){p.Rect(7,0,1,3,0xFFEF83);p.Rect(7,4,1,1,0xFFEF83);p.Rect(2,5,1,2,0xFFFFFF);p.Rect(12,6,1,2,0xFFFFFF);}
        }
        return FoxScene(p.Image());
    }

    Image VanillaTile(bool grass,int seed)
    {
        int n=grass?15:20;
        var p=new Pixels(n,n);
        var rng=new Random(seed+81);
        p.Rect(0,0,n,n,grass?0x254437u:0x623343u);
        p.Rect(1,1,n-2,n-3,grass?0x508550u:0xB16B42u);
        p.Rect(1,1,n-2,1,grass?0xA2D35Eu:0xFFBE6Cu);
        for(int i=0;i<8;i++)p.Rect(rng.Next(2,n-4),rng.Next(3,n-3),2,1,grass?0x407141u:0x995137u);
        if(grass)
            p.Sprite(4,4,"gl",[0x8ACE52,0xC1EC71],"   l","   g  l","g  g g"," gggg","  gg");
        else
            p.Sprite(4,5,"#slt",[0x753F35,0xBE794E,0xFFDB92,0xE39853],
                "     ####","   ##llll#","  #llllttt#"," #lltttttt#","#tttttsss#"," #sssss##","  #####");
        return FoxScene(p.Image());
    }

    Image VanillaFind(int id,int size)
    {
        int n = size / 4;
        if (id == 12 && n == 13) return FoxScene(VanillaIcons.SmallChest().Image());
        var p = new Pixels(n, n);
        int offset = (n - 16) / 2;
        VanillaIcons.Find(id).Stamp(p, offset, offset, 1);
        return FoxScene(p.Image());
    }
}
