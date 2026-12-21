using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LauncherLab;

internal static class Brand
{
    static readonly BitmapSource Portal = Draw();
    public static BitmapSource Get() => Portal;

    // 24 original pixels per edge. Each square in the grid stays a single colour.
    static BitmapSource Draw()
    {
        const int size = 24;
        string[] rows =
        [
            "....################....",
            "....#Wttt#WWWW#aaaW#....",
            "..###assa#tasa#shhs###..",
            "..#Wtsssh#hshd#dhhhaW#..",
            ".##aaahdd######dddsss##.",
            ".#ttsh#rffffffffr#dhaa#.",
            ".#tah#rffooooooyor#dsa#.",
            ".#ash#rfyooyyooffr#dhs#.",
            ".#dhd#rffooyyooffr#ddd#.",
            ".#tsh#rfooowwooyfr#dha#.",
            ".#ash#rfooywwyoofr#dhs#.",
            ".#ssh#rfoywwwwyofr#dhh#.",
            ".#hhh#rfwwwwwwwwfr#ddd#.",
            ".#tsh#rfoywwwwyofr#dha#.",
            ".#ash#rfooywwyoofr#dhs#.",
            ".#ssh#ryooowwooofr#dhh#.",
            ".#hhh#rfoooyyooowr#ddd#.",
            ".#tsh#rffooooooffr#dha#.",
            ".#ash#royoyyyyoyor#dhs#.",
            ".#ssh#ffoywwyyyoof#dhh#.",
            ".#ddd#rrffffffffrr#ddd#.",
            "##dd#oywwwwwwwwwwyo#dd##",
            "#atahhhhhhhdddddddddsas#",
            "########################",
        ];
        var data = new uint[size*size];
        for (int y=0; y<size; y++)
        for (int x=0; x<size; x++)
            data[y*size+x] = rows[y][x] switch
            {
                '.' => 0x00000000,
                '#' => 0xFF0A1426,
                'd' => 0xFF143452,
                'h' => 0xFF105678,
                's' => 0xFF157D9B,
                'a' => 0xFF26B5C4,
                't' => 0xFF7DE8ED,
                'W' => 0xFFD8FFFF,
                'r' => 0xFFAD3519,
                'f' => 0xFFFF5A10,
                'o' => 0xFFFF9320,
                'y' => 0xFFFFD044,
                'w' => 0xFFFFFBCC,
                _ => throw new System.InvalidOperationException("Unknown portal ink")
            };
        var image = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, data, size*4);
        image.Freeze();
        return image;
    }
}
