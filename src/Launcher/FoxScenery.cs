using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static void Wildflowers(Pixels p,int start,int end,int level,int seed,bool night)
    {
        var rng=new Random(seed);
        uint stem=night?0x33716Cu:0x438054u;
        uint leaf=night?0x509B8Eu:0xA3C750u;
        for(int x=start;x<end;x+=rng.Next(3,8))
        {
            int y=level+rng.Next(-1,4),h=rng.Next(3,10);
            p.Rect(x,y-h,1,h,stem);
            p.Stroke(x,y-1,x-3,y-4,leaf);
            p.Stroke(x+1,y-2,x+3,y-5,stem);
            if(rng.Next(3)==0){
                uint petal=night?0x9298DAu:rng.Next(2)==0?0xFF9576u:0xFFE581u;
                p.Rect(x-2,y-h,5,1,petal);p.Rect(x-1,y-h-1,3,3,petal);
                p.Rect(x,y-h,1,1,0xFFF9B2);
            }
        }
    }

    Image FoxPond()
    {
        if(VanillaArt)return VanillaPond();
        const int width=348,height=126,horizon=56;
        var p=new Pixels(width,height);
        var rng=new Random(76);
        for(int y=0;y<height;y++)
        {
            uint hue=y<horizon ? Pixels.Mix(0x584D97,0xFF997E,y/42d)
                : Pixels.Mix(0xB5778B,0x183A60,(y-horizon)/59d);
            if(y is >36 and <horizon)hue=Pixels.Mix(hue,0xFFD990,(y-36)/20d);
            p.Rect(0,y,width,1,hue);
        }
        p.Glow(247,39,58,0xFFC668,.9);
        p.Oval(247,39,14,14,0xFFF5B8);
        for(int i=0;i<22;i++)
        {
            int x=rng.Next(width),y=rng.Next(7,40);
            uint cloud=y<25?0xC583A2u:0xF9B08Du;
            p.Rect(x,y,rng.Next(8,38),1,cloud);p.Rect(x+5,y-2,rng.Next(4,17),2,cloud);
            p.Rect(x+2,y+1,rng.Next(6,19),1,0xFFCC9B);
        }
        for(int x=0;x<width;x++)
        {
            int back=32+(int)(7*Math.Sin(x*.043)+3*Math.Sin(.142*x)+19*Math.Exp(-Math.Pow((x-247)/38d,2)));
            int front=44+(int)(6*Math.Cos(x*.045)+3*Math.Sin(x*.091)+9*Math.Exp(-Math.Pow((x-247)/32d,2)));
            p.Rect(x,back,1,horizon-back,0xA56689);
            p.Rect(x,front,1,horizon-front,0x685581);
            if(x%4==0)p.Spruce(x,56,rng.Next(5,12),0x554870,0x62517B);
        }
        for(int x=0;x<width;x+=rng.Next(6,13))
        {
            int h=x<145?rng.Next(19,46):x>297?rng.Next(25,49):rng.Next(8,17);
            if(x<140||x>285)p.Spruce(x,55,h,0x2D3459,0x41456D);
            if(x<115||x>300)p.Rect(x,56,11,rng.Next(2,7),0x51466A);
        }
        p.Rect(0,55,width,1,0x554367);
        for(int i=0;i<240;i++)
        {
            int x=rng.Next(width),y=rng.Next(57,height);
            bool shine=Math.Abs(x-244)<rng.Next(4,12+(y-55)/3);
            uint light=shine ? y<81?0xFFDC87u:0xE89479u : y<75?0xD18A9Bu:0x547495u;
            p.Rect(x,y,rng.Next(2,shine?12:9),1,light);
        }
        for(int i=0;i<3;i++)
        {
            int x=177+i*12,y=17-Math.Abs(i-1)*5;
            p.Stroke(x,y,x+3,y+2,0x603F61);p.Stroke(x+3,y+2,x+6,y-1,0x603F61);
        }
        // The fishing line ends at the centre of the float.
        p.Stroke(83,89,139,47,0x36213C);
        p.Stroke(83,88,139,46,0xFFC275);
        p.Stroke(83,90,139,48,0x61323C);
        p.Stroke(139,46,169,36,0x4C2841);
        p.Stroke(139,45,169,35,0xFFD890);
        p.Stroke(169,35,195,39,0x492440);
        p.Stroke(195,40,195,79,0xFFE7C4);
        for(int i=0;i<4;i++)p.Rect(104+i*9,70-i*7,3,4,0x52253B);
        p.Oval(105,79,5,5,0x292039);p.Oval(105,79,3,3,0xDB8051);p.Rect(104,78,2,2,0xFFCC68);
        p.Shape(0x202236,(0,87),(117,87),(128,96),(104,104),(80,110),(74,126),(0,126));
        for(int x=0;x<117;x++)
        {
            int d=rng.Next(6,12);
            p.Rect(x,90,1,d+5,0x403049);p.Rect(x,87,1,d,0x477358);p.Rect(x,87,1,d/2,0x87AA54);
            p.Rect(x,86+rng.Next(3),1,2,0xDAE979);
        }
        for(int i=0;i<27;i++)
        {
            int x=rng.Next(2,96),y=rng.Next(97,119);
            p.Rect(x,y,rng.Next(2,9),2,0x553749);
        }
        Wildflowers(p,1,28,86,42,false);Wildflowers(p,74,116,88,46,false);
        for(int i=0;i<11;i++)
        {
            int x=rng.Next(275,348),y=rng.Next(89,124);
            p.Oval(x,y,7,2,0x153648);p.Oval(x,y-1,6,1,0x4A9790);
            if(i%4==0){p.Rect(x-2,y-4,5,3,0xFF9A97);p.Rect(x,y-5,1,3,0xFFDE92);}
        }
        for(int x=323;x<348;x+=4){
            int y=rng.Next(92,118);
            p.Stroke(x,126,x-4,y,0x214B52);p.Rect(x-5,y-6,3,8,0x532C43);
            p.Rect(x-5,y-6,1,6,0xD37950);
        }
        return FoxScene(p.Image());
    }

    Image FireflyMeadow()
    {
        if(VanillaArt)return VanillaMeadow();
        const int width=292,height=104;
        var p=new Pixels(width,height);
        var rng=new Random(81);
        for(int y=0;y<height;y++)
            p.Rect(0,y,width,1,Pixels.Mix(0x101A3A,0x5377A0,y/78d));
        for(int i=0;i<72;i++)
            p.Rect(rng.Next(width),rng.Next(2,54),1,1,i%4==0?0xBBC7E5u:0x607AABu);
        p.Glow(215,29,30,0x6EABF6,.62);
        p.Oval(215,29,9,9,0xA6D8F4);p.Oval(218,26,8,8,0x3D598B);
        for(int x=0;x<width;x++)
        {
            int y=54+(int)(7*Math.Sin(x/24d)+4*Math.Sin(x/9d));
            p.Rect(x,y,1,83-y,0x2A4067);
            if(x%5==0)p.Spruce(x,75,rng.Next(14,26),0x253959,0x273D63);
        }
        for(int x=1;x<width;x+=rng.Next(7,15))
        {
            int h=rng.Next(18,34)+(x<39||x>253?20:0);
            p.Spruce(x,82,h,0x132A44,0x1B3951);
        }
        p.Rect(0,83,width,21,0x101D33);
        for(int x=0;x<width;x++)
        {
            int y=83+rng.Next(2);
            p.Rect(x,y,1,rng.Next(5,10),0x1B414A);p.Rect(x,y,1,3,0x28615A);
            if(x%3==0)p.Rect(x,rng.Next(90,103),rng.Next(1,6),1,0x243849);
        }
        Wildflowers(p,0,width,83,77,true);
        for(int i=0;i<18;i++)
        {
            int x=rng.Next(2,width-2),y=rng.Next(52,83);
            p.Glow(x,y,5,0xE3E56D,.44);p.Rect(x,y,1,1,0xFFF395);
        }
        var image=FoxScene(p.Image());
        image.IsHitTestVisible=false;
        return image;
    }
}
