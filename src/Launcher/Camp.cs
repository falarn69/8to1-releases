using System.Windows.Media.Imaging;
namespace LauncherLab;

internal static class Camp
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

    internal static BitmapSource Fox(bool awake)
    {
        var p = new Pixels(40, 40);
        void B(int x, int y, int w, int h, uint c) => p.Rect(x, y, w, h, c);
        const uint ink = 0x291e31, baseCoat = 0xd45520, orange = 0xf47d27, cream = 0xffe6ad, light = 0xffac43;
        B(2, 29, 33, 2, 0x221f34);
        B(5, 31, 24, 1, 0x221f34);
        B(12, 18, 17, 11, ink);
        B(16, 16, 10, 3, ink);
        B(14, 19, 14, 8, baseCoat);
        B(16, 17, 10, 6, orange);
        B(15, 18, 10, 2, light);
        B(22, 25, 7, 4, 0x9a3726);
        for (int i = 0; i < 12; i++)
        {
            int y = 24 - (i > 5 ? (i - 5) : 0);
            B(24 + i, y, 1, 6, ink);
            B(24 + i, y + 1, 1, 4, i > 7 ? cream : orange);
        }
        B(35, 16, 2, 6, ink);
        B(35, 17, 1, 4, cream);
        B(29, 25, 3, 2, baseCoat);
        B(9, 24, 9, 5, cream);
        B(8, 28, 5, 2, ink);
        B(15, 28, 5, 2, ink);
        int top = awake ? 10 : 13;
        void H(int x, int dy, int w, int h, uint color) => B(x, top + dy, w, h, color);
        H(3, 3, 17, 10, ink);
        H(5, 12, 12, 2, ink);
        foreach (int x in new[] { 4, 15 })
        {
            H(x, -2, 4, 6, ink);
            H(x + 1, 0, 2, 4, orange);
            H(x + 1, 2, 2, 2, 0xa53832);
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
            if (awake)
            {
                H(x, 7, 2, 2, ink);
                H(x, 7, 1, 1, 0xffffff);
            }
        }
        H(8, 9, 5, 2, cream);
        H(9, 9, 3, 2, ink);
        H(10, 11, 1, 1, ink);
        return p.Image();
    }
}
