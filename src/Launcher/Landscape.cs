using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LauncherLab;

// Low resolution drawing surface. All coordinates are logical pixels.
internal sealed partial class Pixels(int width, int height)
{
    readonly uint[] data = new uint[width * height];
    public void TintPixel(int x,int y,uint color,double opacity){
        if(x>=0&&y>=0&&x<width&&y<height)data[y*width+x]=(color&0xffffff)|((uint)(Math.Clamp(opacity,0,1)*255)<<24);
    }
    public void Stamp(Pixels dest,int left,int top,int scale){
        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
            uint pixel=data[y*width+x];
            if(pixel!=0)dest.Rect(left+x*scale,top+y*scale,scale,scale,pixel);
        }
    }
    public static uint Mix(uint a, uint b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        uint Channel(int bits) => (uint)Math.Round(((a >> bits) & 255) * (1 - t) + ((b >> bits) & 255) * t);
        return (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }
    public void Rect(int x, int y, int w, int h, uint c)
    {
        int l = Math.Max(0, x), r = Math.Min(width, x + w);
        if (l >= r)
            return;
        for (int j = Math.Max(0, y); j < Math.Min(height, y + h); j++)
            Array.Fill(data, c | 0xff000000, j * width + l, r - l);
    }
    public void Glow(int x, int y, int radius, uint color, double opacity)
    {
        for (int j = Math.Max(0, y - radius); j < Math.Min(height, y + radius); j++)
            for (int i = Math.Max(0, x - radius); i < Math.Min(width, x + radius); i++)
            {
                int k = j * width + i;
                double f = Math.Max(0, 1 - Math.Sqrt((i - x) * (i - x) + (j - y) * (j - y)) / radius);
                double light = Math.Clamp(f * f * opacity, 0, 1);
                if (light == 0) continue;
                // Bgra32 stores straight alpha. Leave the area outside a sprite transparent.
                double alpha = light + (data[k] >> 24) / 255d * (1 - light);
                data[k] = Mix(data[k], color, light / alpha) | ((uint)Math.Round(alpha * 255) << 24);
            }
    }
    public void Shade(int x, int y, uint c, double weight)
    {
        int k = y * width + x;
        data[k] = Mix(data[k], c, weight) | 0xff000000;
    }
    public BitmapSource Image()
    {
        var img = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, data, width * 4);
        img.Freeze();
        return img;
    }
}

internal static class Landscape
{
    static readonly Dictionary<(bool,bool,string,bool),BitmapSource> Cache=new();
    public static BitmapSource Get(bool night,bool day,string season,bool dawn=false)
    {
        var key=(night,day,season,dawn);
        if(!Cache.TryGetValue(key,out var result))Cache[key]=result=Draw(night,!night&&day,season,dawn);
        return result;
    }
    static BitmapSource Draw(bool night, bool noon, string season, bool dawn)
    {
        const int W = 384, H = 216;
        var p = new Pixels(W, H);
        var random = new Random(8101);
        int R(int a, int b) => random.Next(a, b);
        void Box(int x, int y, int w, int h, uint c) => p.Rect(x, y, w, h, c);
        uint Tone(uint day, uint dusk) => night ? dusk : day;
        uint[] sky = dawn ? [0x434579, 0x847EB7, 0xED9EAB, 0xFFCA8D, 0xFFEDB6] : noon ? [0x197ac4, 0x52b9eb, 0x94dff6, 0xc0e9fa, 0xfbf9da] : night ? [0x080f28, 0x1d3466, 0x266391, 0x579ab5, 0xa0e4e6] :
            [0x161a3e, 0x4f4881, 0xc16487, 0xff945d, 0xffdf8b];
        for (int y = 0; y < 130; y++)
        {
            int i = Math.Min(3, y / 30);
            Box(0, y, W, 1, Pixels.Mix(sky[i], sky[i + 1], (y - 30 * i) / 30.0));
        }
        for (int i = 0; !noon && i < (dawn ? 24 : 165); i++)
        {
            int x = R(0, W), y = R(0, 72);
            uint c = Pixels.Mix(sky[Math.Min(3, y / 30)], 0xfff8d7, random.NextDouble() * .72);
            Box(x, y, 1, 1, c);
            if (i % 23 == 0)
            {
                Box(x - 1, y, 3, 1, c);
                Box(x, y - 1, 1, 3, c);
                Box(x, y, 1, 1, 0xffffff);
            }
        }
        int sun = dawn ? 232 : 247, level = dawn ? 94 : noon ? 52 : night ? 62 : 86, radius = dawn ? 19 : noon ? 17 : night ? 18 : 29;
        p.Glow(sun, level, 95, noon ? 0xfffeeau : Tone(0xff9b54, 0x7be6ff), .68);
        for (int y = -radius; y <= radius; y++)
        {
            int w = (int)Math.Sqrt(radius * radius - y * y);
            if (!night && !noon && !dawn && y > 5 && (y % 6 == 0 || y == 19))
                continue;
            Box(sun - w, level + y, 2 * w + 1, 1, dawn ? 0xFFF9C9u : noon ? 0xfffeeau : night ? 0xc6f5ff : Pixels.Mix(0xfffee1, 0xffb949, (y + 8) / 35.0));
        }
        if (night)
        {
            Box(239, 54, 4, 3, 0xa4e4f6);
            Box(242, 53, 4, 5, 0xa4e4f6);
            Box(251, 69, 6, 3, 0xa4e4f6);
            Box(249, 67, 5, 3, 0xa4e4f6);
        }
        void Cloud(int x, int y, int length)
        {
            uint color = Tone(0xb76688, 0x254979), light = Tone(0xffab78, 0x4178a3);
            if (dawn)
            {
                color = 0xCE8CA9;
                light = 0xFFE5AB;
            }
            else if (noon)
            {
                color = 0xf2ffff;
                light = 0xb3d6fc;
            }
            Box(x, y, length, 1, light);
            for (int j = 0; j < length / 4; j++)
            {
                int dx = R(0, length - 6), h = 1 + (int)(Math.Sin(dx * 3.14 / length) * R(2, 8));
                Box(x + dx, y - h, R(4, 15), h, color);
            }
            Box(x - 10, y + 3, length / 3, 1, light);
            Box(x + length - 12, y + 2, 24, 1, light);
        }
        Cloud(146, 70, 69);
        Cloud(271, 55, 51);
        Cloud(325, 62, 70);
        Cloud(190, 85, 44);
        Cloud(264, 83, 56);
        void Ridge(int[] peaks, uint shadow, uint sunlit, int layer)
        {
            if (dawn)
            {
                shadow = new uint[] { 0xAD7D99, 0x746597, 0x433F72 }[layer];
                sunlit = new uint[] { 0xFFD59C, 0xE29990, 0x906C91 }[layer];
            }
            else if (noon)
            {
                shadow = new uint[] { 0x74a7c7, 0x477f9f, 0x256473 }[layer];
                sunlit = new uint[] { 0xd5edf1, 0x8bc2cd, 0x407d84 }[layer];
            }
            for (int k = 0; k < peaks.Length - 2; k += 2)
            {
                int left = peaks[k], right = peaks[k + 2];
                for (int x = left; x < right; x++)
                {
                    double t = (x - left) / (double)(right - left);
                    int y = (int)(peaks[k + 1] * (1 - t) + peaks[k + 3] * t + 1.4 * Math.Sin(x * .43) + 1.2 * Math.Sin(x * .85)) + R(-1, 2);
                    bool lit = (peaks[k + 1] < peaks[k + 3]) == (x < sun);
                    int h = lit ? Math.Max(1, (int)(Math.Sin(x * .33) * 3 + Math.Sin(x * .15) * 4) + 5) : 0;
                    Box(x, y, 1, 128 - y, shadow);
                    if (lit)
                        Box(x, y, 1, Math.Min(128 - y, h), sunlit);
                    if (layer > 0 && R(0, 4) == 1)
                        Box(x, y - R(1, layer * 2 + 2), 1, layer * 2 + 4, shadow);
                }
            }
        }
        Ridge([0, 72, 109, 91, 132, 62, 159, 91, 178, 75, 208, 103, 218, 98, 245, 114, 264, 99, 278, 87, 289, 92, 319, 66, 356, 88, 384, 68],
            Tone(0x875579, 0x365985), Tone(0xe98b79, 0x5886ad), 0);
        Ridge([0, 99, 128, 95, 156, 84, 190, 108, 205, 101, 224, 113, 250, 121, 282, 105, 309, 94, 347, 113, 384, 76],
            Tone(0x51436b, 0x243b66), Tone(0xa85979, 0x39658a), 1);
        Ridge([0, 96, 128, 87, 154, 109, 174, 104, 197, 116, 226, 123, 246, 129, 296, 106, 384, 99],
            Tone(0x332f54, 0x162e52), Tone(0x483459, 0x234160), 2);
        // Lake, reflected sky and broken highlights.
        for (int y = 126; y < 196; y++)
        {
            var col = Pixels.Mix(dawn ? 0xF5AE9Bu : noon ? 0x58c4ddu : Tone(0xe48b84, 0x4f90ad), dawn ? 0x4E538Au : noon ? 0x295a87u : Tone(0x242041, 0x142447), (y - 126) / 42.0);
            Box(0, y, W, 1, col);
            for (int j = 0; j < 24; j++)
            {
                int x = R(125, 318);
                Box(x, y, R(1, 13), 1, Pixels.Mix(col, 0x100d2b, random.NextDouble() * .45));
            }
            int spread = (y - 126) / 3 + 3;
            for (int j = 0; j < 4; j++)
                Box(sun + R(-spread, spread) - 6, y, R(2, 13), 1, Pixels.Mix(noon ? 0xc1f7f9u : Tone(0xffdb81, 0xaafaff), col, random.NextDouble() * .85));
        }
        bool winter=season=="Зима", spring=season=="Весна", autumn=season=="Осень";
        uint snow=noon?0xe9fcffu:Tone(0xffdfd5,0x9ac4e6);
        void Pine(int x, int y, int h, uint dark, uint bright)
        {
            if (noon)
            {
                dark = 0x164653;
                bright = 0x348569;
            }
            if(autumn) {dark=Pixels.Mix(dark,0x762d17,.36);bright=Pixels.Mix(bright,0xff9532,.72);}
            if(spring)bright=Pixels.Mix(bright,0x80e196,.38);
            Box(x - 1, y - h, 2, h, dark);
            for (int i = 0; i < h * .9; i++)
            {
                double t = i / (double)h;
                int w = (int)(h * (.04 + t * .21) * (.45 + .6 * ((t * 5) % 1))) + R(0, 2);
                Box(x - w, y - h + i, 2 * w + 1, 1, dark);
                if (w > 1 && R(0, 3) != 0)
                    Box(x - w, y - h + i, Math.Max(1, w / 3), 1, bright);
                if(winter && (i<3 || (t*5)%1>.84))Box(x-w,y-h+i,w+1,1,Pixels.Mix(dark,snow,.73));
            }
        }
        for (int x = 0; x < 218; x++)
        {
            int bank = 109 + x / 6 + (int)(Math.Sin(x * .08) * 3);
            Box(x, bank, 1, 190 - bank, noon ? 0x20506bu : 0x191c38);
            if (R(0, 4) == 1)
                Pine(x, bank + 4, R(4, 24), 0x191c38, 0x272442);
        }
        for (int x = 274; x < W; x += 3)
            Pine(x, 134, R(8, 29), 0x24223e, 0x362944);
        Pine(348, 130, 68, 0x211c33, 0x553445);
        Pine(362, 127, 83, 0x181a33, 0x38283f);
        // Cabin with staggered shingle roof, loft and warm window grids.
        void Cabin(int x, int y)
        {
            void B(int a, int b, int w, int h, uint c) => Box(x + a, y + b, w, h, c);
            B(0, -17, 40, 18, 0x351e2c);
            for (int j = 0; j < 6; j++)
            {
                B(-1, -16 + 3 * j, 21, 2, 0x864133);
                B(20, -16 + 3 * j, 21, 2, 0x552c30);
            }
            B(30, -34, 5, 12, 0x392239);
            B(29, -35, 7, 2, 0x271e32);
            B(30, -33, 1, 6, 0xae5942);
            for (int i = 0; i < 17; i++)
            {
                B(10 - i, -34 + i, 22 + i * 2, 2, 0x191931);
                B(12 + i, -34 + i, 19, 1, i % 4 == 0 ? 0x60405au : 0x40304a);
                B(10 - i, -34 + i, 2, 1, 0xff9452);
                if (i > 2)
                    B(11 - i, -33 + i, i * 2 - 3, 1, i % 3 == 0 ? 0x763230u : 0x4b2831);
            }
            B(-5, -17, 51, 2, 0x20172b);
            B(-2, -15, 2, 15, 0x362133);
            B(19, -15, 2, 16, 0x321f2a);
            B(8, -25, 4, 5, 0xffbc53);
            B(9, -24, 2, 3, 0xffef9c);
            void Window(int a, int b)
            {
                B(a - 1, b - 1, 9, 10, 0x291e2b);
                B(a, b, 7, 7, 0xff9a34);
                B(a, b, 7, 3, 0xffe684);
                B(a + 3, b, 1, 7, 0x7a3822);
                B(a, b + 3, 7, 1, 0x743121);
                B(a - 1, b + 7, 9, 1, 0xdf7034);
                p.Glow(x + a + 3, y + b + 3, 12, 0xff8222, .33);
            }
            Window(2, -12);
            Window(26, -12);
            B(11, -12, 6, 12, 0x321b2c);
            B(12, -11, 4, 10, 0x613532);
            B(12, -6, 1, 1, 0xffde77);
            B(-2, 0, 45, 6, 0x191525);
            B(-1, 1, 40, 1, 0x47273a);
            for (int i = 0; i < 7; i++)
            {
                B(31 + i / 2, -38 - 2 * i, 3 + i % 3, 2, Tone(0xbe7185, 0x58618a));
            }
        }
        Cabin(295, 129);
        if(winter){
            for(int i=0;i<17;i++) {
                Box(305-i,94+i,3,2,snow);
                Box(307+i,94+i,18,1,Pixels.Mix(snow,0x354470,.29));
            }
            Box(288,111,53,1,snow);
        }
        for (int x = 258; x < W; x++)
        {
            int y = x >= 293 && x < 338 ? 132 : 133 + Math.Max(0, (293 - x) / 4) + (int)(2 * Math.Sin(x * .09));
            Box(x, y, 1, H - y, noon ? 0x1b4153u : 0x121425);
            if (x < 265 && x % 3 == 1)
                Box(x - 2, y + R(1, 7), 3, 9, 0x121425);
            int rock = R(2, 16);
            Box(x, y, 1, rock, 0x2d2336);
            Box(x, y, 1, R(2, 5), 0x552d3b);
            Box(x, y, 1, 1, Tone(0xf58349, 0x527f89));
            if (x < 295 && R(0, 3) == 0)
                Box(x, y - R(1, 4), 1, 4, 0x883b32);
        }
        Pine(283, 139, 47, 0x16182c, 0x643749);
        Pine(276, 140, 31, 0x1a192e, 0x643749);
        Pine(364, 150, 76, 0x111425, 0x292039);
        Pine(383, 145, 116, 0x0d1020, 0x201c34);
        for (int x = 0; x < W; x++)
        {
            int y = 151 + (int)(14 * Math.Sin((x - 119) * .019) + 3 * Math.Sin(.12 * x));
            Box(x, y, 1, H - y, noon ? 0x174351u : 0x0d1122);
            if (x % 4 == 0 && (x < 205 || x > 340))
                Pine(x, y + 12, R(13, 40), 0x0d1122, 0x12162b);
        }
        // Near shore. A ledge of grass and a stone fire pit at the water's edge.
        uint turf = noon ? 0x599a47u : Tone(0x82464C, 0x275360);
        uint reed = noon ? 0xa4cc5du : Tone(0xc97453, 0x417b83);
        if(winter){turf=Pixels.Mix(snow,0x305787,.35);reed=snow;}
        if(autumn){turf=0xb84e26;reed=0xffb042;}
        if(spring){turf=0x50854e;reed=0xa4d76d;}
        uint soil = noon ? 0x265647u : Tone(0x2d233a, 0x152840);
        for (int x = 0; x < W; x++)
        {
            int y = 176 + (int)(3 * Math.Sin(.03 * x) + Math.Sin(.21 * x));
            if (x > 242 && x < 344)
                y = 175;
            Box(x, y, 1, H - y, soil);
            Box(x, y, 1, R(2, 7), turf);
            Box(x, y, 1, 1, reed);
            if (!winter && (x < 246 || x > 338) && R(0, 3) != 1)
            {
                int grass = R(1, 7);
                Box(x, y - grass, 1, grass + 1, turf);
                if (R(0, 4) == 1)
                    Box(x, y - grass, 1, 2, reed);
            }
            for (int j = 0; j < 4; j++)
                Box(x, y + R(3, 24), R(1, 5), 1, Pixels.Mix(soil, turf, random.NextDouble() * .65));
        }
        void Flower(int x, int y, uint color)
        {
            Box(x, y - 5, 1, 6, noon ? 0x439756u : 0x327060);
            Box(x - 2, y - 2, 2, 1, 0x56a96f);
            Box(x + 1, y - 3, 2, 1, 0x357459);
            Box(x - 1, y - 6, 3, 2, color);
            Box(x, y - 7, 1, 4, color);
            Box(x, y - 6, 1, 1, 0xffd362);
        }
        for (int i = 0; i < 34; i++)
        {
            int x = R(165, 384);
            if (x > 243 && x < 332)
                continue;
            if(winter || autumn)continue;
            if(spring)Flower(x+3,R(177,201),0xffbdde);
            Flower(x, R(177, 208), new uint[] { 0xff805f, 0xecc173, 0xba9cd8, 0xf4ceb0 }[i % 4]);
        }
        for (int x = 0; x < W; x += R(2, 6))
        {
            int h = R(3, 13);
            Box(x, H - h, R(1, 4), h, noon ? 0x173b40u : 0x101326);
        }
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            double mask = Math.Max(Math.Clamp((216 - x) / 142.0, 0, 1) * (noon ? .48 : .73), Math.Clamp((y - 173) / 50.0, 0, 1) * .84);
            if (mask > 0)
                p.Shade(x, y, noon ? 0x113347u : 0x0d1221, mask);
        }
        p.Glow(276, 170, 41, 0xff8234, noon ? .22 : .67);
        for (int k = 0; k < 8; k++)
        {
            int x = 265 + 3 * k, y = 175 - R(0, 3);
            Box(x, y, 3, 3, 0x332332);
            Box(x, y, 3, 1, 0xa47460);
        }
        return p.Image();
    }
}


