using System.Windows.Media.Imaging;

namespace LauncherLab;

internal static partial class Camp
{
    // The full-size fox rests on row 62, with room above for hats and moving ears.
    internal static BitmapSource Portrait(FoxSave fox, bool awake = true, int look = 0, int wag = 0, bool blink = false)
    {
        var p = new Pixels(80, 80);
        const uint ink = 0x281C32;
        var (rust, coat, cream, light) = CoatPalette(fox.Coat);
        uint deep = Pixels.Mix(rust, ink, .42), sand = Pixels.Mix(cream, rust, .30);
        int wear = fox.ExtraWear;
        p.Contact(40,62,33,3);
        p.Shape(ink, (17,57),(21,42),(36,33),(48,32),(55,35),(60,42),(60,58),(55,62),(18,62));
        p.Shape(rust, (20,56),(27,41),(38,34),(48,34),(54,37),(58,43),(58,57),(54,60),(20,60));
        p.Shape(coat,(25,43),(39,34),(48,34),(54,37),(57,43),(53,49),(39,48),(36,52),(25,49));
        p.Shape(light,(34,38),(40,34),(48,34),(53,37),(44,36),(42,38),(41,37));
        p.Shape(sand,(14,47),(37,44),(33,51),(36,50),(32,56),(33,60),(16,60));
        p.Shape(cream,(16,47),(30,47),(27,52),(30,51),(25,57),(18,58));
        for (int i = 0; i < 2; i++)
        {
            int x = 16 + i * 13;
            p.Oval(x,59,7,3,ink);
            p.Oval(x,59,5,2,deep);
            p.Rect(x-4,57,8,2,rust);
            p.Rect(x-4,58,4,1,light);
            p.Rect(x-2,60,1,2,ink);
        }

        bool comet = (wear & 64) != 0;
        uint tail = comet ? 0x7955BDu : (wear & 128) != 0 ? 0xF3884Eu : coat;
        uint tip = comet ? 0xBFF7FFu : cream;
        uint tailShade = Pixels.Mix(tail, ink, .38);
        int t = awake ? wag : 3;
        p.Shape(ink,(37,59),(42,51),(53,48),(61,44+t),(66,37+t),(68,39+t),(74,29+t),
            (76,42+t),(74,49+t),(76,48+t),(71,56),(62,62),(47,64),(39,63));
        p.Shape(tailShade,(39,59),(44,52),(54,50),(63,45+t),(67,40+t),(69,41+t),
            (73,34+t),(74,43+t),(71,51),(73,51),(69,55),(61,60),(47,62),(40,61));
        p.Shape(tail,(39,59),(44,52),(54,50),(63,45+t),(67,46+t),(65,53),(58,58),(58,56),(52,59),(46,58));
        p.Shape(tip,(59,48+t),(63,44+t),(66,40+t),(68,42+t),(73,34+t),(74,42+t),(71,50+t),
            (67,54),(67,50),(62,54),(63,49),(58,51));
        p.Stroke(44,53,55,50,comet?0x80CEFFu:light);
        if (comet) { p.Rect(63,32+t,1,7,0xFFEB91); p.Rect(61,35+t,5,1,0xFFEB91); }
        if ((wear & 16) != 0)
        {
            p.Shape(ink,(33,32),(47,33),(60,48),(38,50));
            p.Shape(0xB13253,(35,34),(46,34),(57,47),(38,48));
            p.Stroke(38,47,56,46,0xFFC668);
            p.Stroke(42,35,49,44,0xE55A6B);
        }
        if ((wear & 1) != 0)
        {
            p.Rect(40,24,10,5,ink); p.Rect(42,25,6,2,0xFCBC62);
            p.Rect(36,27,19,21,ink); p.Rect(37,28,16,18,0x854632);
            p.Rect(38,29,14,7,0xC56C38); p.Rect(38,29,14,1,0xFFE595);
            p.Rect(39,38,12,7,ink); p.Rect(40,39,10,5,0xBA6135);
            p.Rect(43,34,4,5,ink); p.Rect(44,35,2,3,0xFFCA52);
        }
        if ((wear & 2) != 0)
            for (int i=0; i<3; i++)
            {
                int y=34+i*4, end=61-i*4;
                p.Shape(ink,(36,y),(end,y-10),(end-4,y),(38,y+5));
                p.Shape(i==0?0xFFF9E6u:0xA7DFFFu,(37,y+1),(end-2,y-8),(end-5,y-1),(38,y+3));
            }
        int drop = awake ? 0 : 6;
        void R(int x,int y,int w,int h,uint c) => p.Rect(x,y+drop,w,h,c);
        if (fox.Hat==2 || (wear&8)!=0)
        {
            void Fold(uint color,params (int X,int Y)[] corners) =>
                p.Shape(color,corners.Select(pt=>(pt.X,pt.Y+drop)).ToArray());
            Fold(ink,(10,43),(30,43),(37,40),(38,45),(34,49),(23,52),(15,51),(11,49));
            Fold(fox.Hat==2?0x268F98u:0xB83451u,(12,44),(31,44),(36,42),(36,45),(31,48),(22,51),(14,49));
            if (fox.Hat==2)
            {
                Fold(ink,(31,46),(35,43),(39,47),(42,49),(39,53),(36,51),(38,55),(32,57),(29,50));
                Fold(0x205562,(34,45),(38,47),(41,49),(39,51),(33,48));
                Fold(0x39ABAA,(31,47),(35,46),(35,50),(37,54),(33,55),(30,50));
                p.Stroke(32,53+drop,36,52+drop,0x98E6CE);
                R(32,55,1,2,0x268F98);R(35,54,1,2,0x268F98);
                p.Stroke(16,49+drop,22,50+drop,0x6AC9B9);
            }
            if ((wear&8)!=0) { p.Oval(24,52+drop,3,3,ink); p.Oval(24,52+drop,2,2,0xF4A328); R(23,51,2,1,0xFFF6AB); }
        }

        // Both ears and cheeks use the same outline, mirrored about the muzzle.
        for(int side=0;side<2;side++)
        {
            int X(int x)=>side==0?x:46-x;
            int Y(int y)=>y+drop;
            p.Shape(ink,(X(6),Y(33)),(X(5),Y(15)),(X(9),Y(16)),(X(21),Y(28)));
            p.Shape(coat,(X(8),Y(31)),(X(7),Y(18)),(X(19),Y(29)));
            p.Shape(deep,(X(10),Y(31)),(X(9),Y(22)),(X(16),Y(29)));
            p.Shape(0xF28875,(X(11),Y(31)),(X(11),Y(26)),(X(15),Y(30)));
        }
        p.Shape(ink,(4,34+drop),(10,28+drop),(17,24+drop),(29,24+drop),(36,28+drop),(42,34+drop),
            (40,36+drop),(44,40+drop),(40,40+drop),(42,43+drop),(32,47+drop),(25,49+drop),
            (19,49+drop),(9,46+drop),(4,43+drop),(6,41+drop),(2,40+drop),(6,36+drop));
        p.Shape(coat,(6,34+drop),(17,26+drop),(29,26+drop),(40,34+drop),(38,36+drop),(41,39+drop),
            (30,44+drop),(15,44+drop),(5,39+drop),(9,36+drop));
        R(17,26,12,1,light); R(14,28,5,1,light); R(20,29,2,1,light);
        for(int side=0;side<2;side++)
        {
            int X(int x)=>side==0?x:46-x;
            p.Shape(cream,(X(6),39+drop),(X(11),38+drop),(X(10),36+drop),(X(18),40+drop),
                (X(23),37+drop),(X(23),47+drop),(X(18),47+drop),(X(8),43+drop),(X(10),41+drop));
            p.Stroke(X(10),43+drop,X(18),46+drop,sand);
            int x=side==0?13:29;
            if(awake && !blink)
            {
                R(x,32,4,6,ink);R(x-1,33,6,4,ink);
                R(x+1+look,33,2,2,0xFFFFFF); R(x+1,36,2,1,0x795066);
            }
            else {R(x-1,36,6,1,ink); R(x,37,4,1,ink);}
            R(x-1,30,4,1,light);
            R(side==0?10:32,39,4,1,0xF49A79);
        }
        R(20,39,6,2,ink); R(21,41,4,1,ink); R(21,39,2,1,0x866274);
        R(22,42,2,2,ink); R(20,44,2,1,ink); R(24,44,2,1,ink);
        if (fox.Coat==7) {R(24,29,1,3,cream); R(23,30,3,1,cream); R(18,28,1,1,cream);}
        PortraitHat(p,fox.Hat,wear,drop);
        return p.Image();
    }

    static void PortraitHat(Pixels p,int hat,int wear,int drop)
    {
        const uint ink=0x291E35, gold=0xFFB63F, pale=0xFFF1B6;
        void R(int x,int y,int w,int h,uint c)=>p.Rect(x,y+drop,w,h,c);
        if((wear&32)!=0){
            p.Shape(ink,(7,26+drop),(35,25+drop),(39,27+drop),(40,35+drop),(37,33+drop),(35,35+drop),(35,30+drop),(9,31+drop));
            R(9,27,28,3,0x78509E);R(11,27,21,1,0xBB92D7);R(34,27,3,2,gold);
        }
        switch(hat)
        {
            case 1:
                for(int y=0;y<12;y++){
                    int w=5+y*3/4;
                    R(23-w,15+y,w*2,1,ink); R(24-w,15+y,w*2-2,1,y<5?0xF37550u:0xC93546u);
                }
                R(8,25,30,5,ink); R(9,26,28,3,0xFFE7BD); R(11,26,23,1,0xFFFFEF);
                for(int x=12;x<36;x+=4) R(x,27,1,2,0xCEA685);
                for(int x=15;x<30;x+=4) p.Stroke(x,24+drop,20+(x-15)/2,18+drop,0xF47970);
                p.Oval(22,14+drop,4,3,ink);p.Oval(22,14+drop,3,2,pale); break;
            case 3:
                R(12,24,22,6,ink);R(13,25,20,4,gold);
                foreach(int x in new[]{13,21,29}){
                    int y=(x==21?16:19)+drop;
                    p.Shape(ink,(x+1,y),(x+5,25+drop),(x-2,25+drop));
                    p.Shape(gold,(x+1,y+2),(x+4,26+drop),(x-1,26+drop));
                    p.Stroke(x+1,y+2,x,24+drop,pale);
                }
                R(14,27,18,1,pale);R(20,24,6,5,0xA55732);R(21,25,4,3,0x3BB5C2);R(22,25,2,1,0xBDFFF6);break;
            case 4:
                R(8,26,30,3,0x265659);
                for(int i=0;i<5;i++){
                    int x=11+i*6,y=i%2==0?25:23;
                    R(x-3,y,7,3,0x5E9862); R(x-1,y-2,3,6,0xFFAF9D);
                    R(x-2,y-1,5,4,i%2==0?0xFC7693u:0xFFEDCAu);R(x-1,y,2,2,gold);
                }break;
            case 5:
                R(4,32,38,2,ink);
                foreach(int x in new[]{7,25}){
                    R(x,31,14,8,ink);R(x+1,39,12,1,ink);R(x+2,33,10,5,0x204575);
                    R(x+2,33,10,1,0x4583B2);R(x+3,34,3,2,0xA2F0FF);R(x+7,34,1,1,0xBFEFFF);
                }break;
            case 6:
                p.Shape(ink,(10,28+drop),(19,10+drop),(36,8+drop),(29,16+drop),(35,28+drop));
                p.Shape(0x734490,(12,27+drop),(20,11+drop),(33,9+drop),(27,15+drop),(33,27+drop));
                R(6,26,34,4,ink); R(8,27,30,1,0xAD7CD2);R(13,23,19,3,gold);
                R(20,22,6,5,ink);R(21,23,4,3,0x75DFDE);R(34,7,1,5,pale);R(32,9,5,1,pale);break;
            case 7:
                p.Shape(ink,(4,30+drop),(5,20+drop),(11,14+drop),(17,11+drop),(29,11+drop),(36,14+drop),(41,21+drop),(42,31+drop),(38,31+drop),(37,21+drop),(32,16+drop),(27,15+drop),(18,15+drop),(12,17+drop),(8,22+drop),(8,30+drop));
                p.Stroke(10,17+drop,17,13+drop,0x76E7DC);R(17,12,11,1,0x76E7DC);
                foreach(int x in new[]{3,36}){
                    R(x,29,7,12,ink);R(x+1,30,5,9,0x288CA2);
                    R(x+2,31,2,6,0x7FF3E0);R(x+1,38,5,1,0x214B79);
                }break;
        }
        if((wear&4)!=0){
            p.Shape(ink,(30,19+drop),(34,19+drop),(37,22+drop),(42,18+drop),(44,20+drop),(43,27+drop),(39,28+drop),(36,26+drop),(32,28+drop),(30,26+drop));
            R(31,20,5,7,0xB32E55);R(38,20,5,7,0xD43F60);R(32,21,2,2,0xFF8F89);
            R(39,21,3,2,0xFF8F89);R(35,22,4,4,ink);R(36,23,2,2,gold);
        }
    }
}
