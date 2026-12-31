using System.Windows.Media.Imaging;
namespace LauncherLab;

internal static partial class Camp
{
    internal static BitmapSource Fire(int phase)
    {
        var p = new Pixels(24, 24);
        void B(int x, int y, int w, int h, uint c) => p.Rect(x, y, w, h, c);
        B(3, 18, 18, 3, 0x52242a);
        B(5, 20, 13, 2, 0x352331);
        B(4, 17, 14, 2, 0x9c4530);
        B(6, 18, 12, 1, 0xfa6f22);
        for (int x = 5; x < 19; x++)
        {
            int h = (int)(3 + (1 - Math.Abs(x - 12) / 9.0) * (7 + 3 * Math.Sin(.9 * x + phase * 2 * Math.PI / 9) + 1.4 * Math.Cos(4 * x - phase * 4 * Math.PI / 9)));
            int sway = (int)Math.Round(Math.Sin(phase * 2 * Math.PI / 9));
            B(x, 18 - h, 1, h, 0xfa4925);
            B(x + sway, 19 - h, 1, h - 2, 0xff8424);
            B(x, 18 - h / 2, 1, h / 2 + 1, 0xffcd46);
            if (x > 7 && x < 16)
                B(x, 18 - h / 3, 1, h / 3 + 1, 0xfff5aa);
        }
        B(8 + phase % 3, 9 - phase, 1, 1, 0xffc258);
        B(16 - phase % 2, 9 - (phase + 5) % 9, 1, 1, 0xff9533);
        B(4, 18, 4, 3, 0x783c28);
        B(5, 18, 2, 2, 0xe68c47);
        B(16, 19, 4, 3, 0x74342c);
        B(17, 19, 2, 2, 0xf5a445);
        return p.Image();
    }

    static (uint Base, uint Coat, uint Cream, uint Light) CoatPalette(int coat) => coat switch {
            1=>(0x899fbeu,0xe0f3ffu,0xffffffu,0xf5ffffu),
            2=>(0x38334eu,0x514b68u,0xd6c6bdu,0x77718fu),
            3=>(0xcf791cu,0xffbf22u,0xfff5b2u,0xffe96du),
            4=>(0xaf6339u,0xe9a868u,0xffedcbu,0xffcd86u),
            5=>(0x55647du,0xa8bbd2u,0xf5fcffu,0xdbe7fau),
            6=>(0x387987u,0x71d6cbu,0xe2fff7u,0xadffecu),
            7=>(0x3e337bu,0x7763c1u,0xe3deffu,0xab9aeau),
            _=>(0xd45520u,0xf47d27u,0xffe6adu,0xffac43u)};

    internal static BitmapSource Fox(bool awake,int coat=0,int hat=0,int look=0,int wag=0,bool blink=false,int step=-1,int extraWear=0,int stretch=0,int ears=0)
    {
        var p = new Pixels(40, 40);
        void B(int x, int y, int w, int h, uint c) => p.Rect(x, y, w, h, c);
        const uint ink=0x291e31;
        var (baseCoat, orange, cream, light) = CoatPalette(coat);
        B(2, 29, 33, 2, 0x221f34);
        B(5, 31, 24, 1, 0x221f34);
        B(12, 18, 17, 11, ink);
        B(16, 16, 10, 3, ink);
        B(14, 19, 14, 8, baseCoat);
        B(16, 17, 10, 6, orange);
        B(15, 18, 10, 2, light);
        B(22, 25, 7, 4, baseCoat);
        for (int i = 0; i < 12; i++)
        {
            int y = 24 + wag*i/10 - (i > 5 ? (i - 5) : 0);
            B(24 + i, y, 1, 6, ink);
            B(24 + i, y + 1, 1, 4, i > 7 ? cream : orange);
        }
        B(35, 16+wag, 2, 6, ink);
        B(35, 17+wag, 1, 4, cream);
        B(29, 25, 3, 2, baseCoat);
        B(9, 24, 9, 5, cream);
        B(8, 28, 5, 2, ink);
        B(15, 28, 5, 2, ink);
        if(step>=0){
            int stride=new[]{-2,0,2,0}[step];
            foreach(int x in new[]{10,15,21,26}){
                int dx=(x==10||x==26)?stride:-stride;
                int lift=(x==10||x==26?step==1:step==3)?2:0;
                B(x,26,3,5-lift,baseCoat);
                B(x+dx,30-lift,4,3,ink);
                B(x+dx+1,30-lift,2,1,cream);
            }
        }
        // A waking fox reaches both forepaws forward and raises its haunches.
        if (stretch > 0)
        {
            B(18,16-stretch,9,3+stretch,ink);
            B(19,17-stretch,7,3+stretch,orange);
            B(20,17-stretch,5,1,light);
            B(8-2*stretch,27,11+2*stretch,3,cream);
            B(7-2*stretch,28,5,3,ink);
            B(14-stretch,28,5,3,ink);
        }
        DrawFoxGear(p,extraWear,wag);
        int top = awake ? 10+2*stretch : 13;
        void H(int x, int dy, int w, int h, uint color) => B(x, top + dy, w, h, color);
        H(3, 3, 17, 10, ink);
        H(5, 12, 12, 2, ink);
        foreach (int x in new[] { 4, 15 })
        {
            int flick = (x == 4 ? -1 : 1) == ears ? ears : 0;
            int lift = Math.Abs(flick);
            H(x, 0, 4, 4, ink);
            H(x+flick, -2+lift, 4, 4, ink);
            H(x+flick+1, 0, 2, 3, orange);
            H(x+1, 2, 2, 2, 0xa53832);
        }
        H(4, 4, 15, 7, orange);
        H(5, 4, 13, 1, light);
        H(4, 5, 1, 5, light);
        H(17, 5, 2, 6, baseCoat);
        H(4, 10, 15, 2, cream);
        H(6, 11, 10, 2, cream);
        foreach (int x in new[] { 6, 13 })
        {
            H(x, 8, 3, 1, ink);
            if (awake&&!blink)
            {
                H(x+(look>0?1:0), 7, 2, 2, ink);
                H(x+(look>0?2:look==0?1:0), 7, 1, 1, 0xffffff);
            }
        }
        H(8, 9, 5, 2, cream);
        H(9, 9, 3, 2, ink);
        H(10, 11, 1, 1, ink);
        if((extraWear & 4)!=0){
            H(15,0,3,4,0xb32e55);H(19,0,3,4,0xe75074);H(18,1,1,2,0xffd376);
        }
        if((extraWear & 32)!=0){
            H(4,3,15,2,0x3f53ab);H(6,3,10,1,0x8ddcfa);
        }
        if(coat==7){H(5,5,1,1,0xffefb9);H(15,5,1,1,0xffefb9);B(23,19,1,3,0xffdf8b);B(22,20,3,1,0xffdf8b);}
        if((extraWear & 8)!=0){
            H(11,13,9,1,0xba3453);H(13,14,3,2,0xf7a027);H(13,14,2,1,0xffeb83);H(14,16,1,1,ink);
        }
        if(hat==4){
            H(4,2,15,2,0x347351);for(int i=0;i<4;i++){H(5+i*4,1-i%2,3,3,i%2==0?0xff8597u:0xfff0ccu);H(6+i*4,2-i%2,1,1,0xfcb94c);}
        }
        if(hat==5){
            H(3,6,17,1,ink);foreach(int i in new[]{4,12}){H(i,6,7,4,ink);H(i+1,7,5,2,0x275285);H(i+2,7,2,1,0xa8efff);}
        }
        if(hat==6){
            H(3,3,17,2,ink);H(6,0,11,3,0x643a91);H(8,-3,8,3,0x8860c3);H(11,-5,6,2,0xa680ea);H(15,-6,3,2,0xeeb266);H(6,2,11,1,0xf4af51);
        }
        if(hat==7){
            H(4,-3,15,2,ink);H(6,-3,10,1,0x7ef1df);foreach(int i in new[]{2,18}){H(i,-1,2,8,ink);H(i-1,5,4,6,ink);H(i,6,2,4,0x3fc7c4);}
        }
        if(hat==1){H(4,2,15,3,0x993449);H(6,-1,11,4,0xe44f45);H(8,-3,7,3,0xff7751);H(10,-5,3,3,cream);H(4,4,15,1,cream);}
        if(hat==2){H(17,12,6,2,0x258594);H(19,14,3,3,0x4bdacf);H(20,15,5,2,0x258594);H(18,12,4,1,0x82f0e2);}
        if(hat==3){H(6,1,11,3,0xffad28);foreach(var x in new[]{6,10,14})H(x,-1,3,3,0xffdf53);H(10,1,3,2,0x3bc3cc);}
        return p.Image();
    }
}
