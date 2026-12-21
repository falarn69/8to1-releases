using System.Windows.Media.Imaging;
namespace LauncherLab;

internal static class Sprites
{
    // One grid and a common ink colour keep the silhouettes consistent.
    static readonly Dictionary<string, BitmapSource> images = new();
    public static BitmapSource Get(string name)
    {
        if (images.TryGetValue(name, out var image))
            return image;
        var p = new Pixels(24, 24);
        void B(int x, int y, int w, int h, uint c) => p.Rect(x, y, w, h, c);
        const uint ink = 0x100f22;
        if (name == "grass")
        {
            for (int i = 0; i < 10; i++)
            {
                B(1 + i, 6 - i / 2, 1, 13 + i, ink);
                B(22 - i, 6 - i / 2, 1, 13 + i, ink);
            }
            for (int i = 0; i < 10; i++)
            {
                B(2 + i, 7 - i / 2, 1, 11 + i, 0xa55735);
                B(21 - i, 7 - i / 2, 1, 11 + i, 0x733e34);
                B(2 + i, 7 - i / 2, 1, 2 * (i / 2) + 1, 0x97db51);
                B(21 - i, 7 - i / 2, 1, 2 * (i / 2) + 1, 0x97db51);
                B(2 + i, 8 + i / 2, 1, 3 + (i / 3) % 2, 0x58ab43);
                B(21 - i, 8 + i / 2, 1, 3 + (i / 3) % 2, 0x23774b);
                B(2 + i, 7 - i / 2, 1, 1, 0xddf58a);
            }
            B(8, 6, 3, 1, 0x6bbd3f);
            B(14, 8, 2, 1, 0x67b841);
            B(11, 4, 3, 1, 0xc0f172);
            B(4, 13, 2, 2, 0xdb8247);
            B(7, 16, 2, 1, 0x673732);
            B(9, 18, 2, 2, 0xc9773d);
            B(17, 15, 2, 2, 0x4c2631);
            B(13, 17, 2, 1, 0xb06539);
        }
        else if (name == "crystal")
        {
            for (int i = 0; i < 10; i++)
            {
                int w = Math.Min(i + 1, 6);
                B(12 - w, 2 + i, 2 * w, 1, ink);
                B(12 - w, 21 - i, 2 * w, 1, ink);
                B(13 - w, 2 + i, w - 1, 1, 0x9ff9ff);
                B(12, 2 + i, w - 1, 1, 0x419af4);
                B(13 - w, 21 - i, w - 1, 1, 0x528fea);
                B(12, 21 - i, w - 1, 1, 0x395bc2);
            }
            B(10, 6, 2, 6, 0xe2fffa);
            B(12, 10, 3, 8, 0x3067d9);
            for (int j = 0; j < 10; j++)
            {
                int x = 2 + j / 2, y = 10 + j;
                B(x, y, 4, 1, 0x3e68cc);
                B(x, y, 2, 1, 0x74d9ff);
            }
            for (int j = 0; j < 8; j++)
            {
                int x = 18 - j / 2, y = 12 + j;
                B(x, y, 4, 1, 0x4467cc);
                B(x, y, 2, 1, 0x67bbff);
            }
            B(19, 3, 1, 5, 0xe0fffe);
            B(17, 5, 5, 1, 0xe0fffe);
            B(3, 5, 1, 1, 0x73c6ff);
        }
        else if (name == "chest")
        {
            B(2, 6, 20, 15, ink);
            B(4, 4, 16, 2, ink);
            B(3, 7, 18, 12, 0x8c4122);
            B(4, 6, 16, 5, 0xf99529);
            B(4, 13, 16, 6, 0xd66c24);
            B(5, 5, 14, 2, 0xffd66b);
            B(4, 11, 16, 2, 0x582e27);
            B(4, 13, 16, 1, 0xffb03e);
            B(4, 16, 16, 1, 0xb15020);
            foreach (int x in new[] { 4, 17 })
            {
                B(x, 6, 3, 13, 0x562b23);
                B(x, 6, 2, 13, 0x794538);
                B(x, 6, 2, 1, 0xe39143);
                B(x, 11, 3, 2, ink);
                B(x, 17, 2, 1, 0xbd732f);
            }
            B(9, 9, 6, 7, ink);
            B(10, 10, 4, 5, 0xefaf44);
            B(10, 10, 4, 2, 0xffec94);
            B(11, 12, 2, 2, 0x522d2c);
        }
        return images[name] = p.Image();
    }
}
