using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace LauncherLab;

internal sealed partial class Pixels
{
    public void Stroke(int x, int y, int endX, int endY, uint ink)
    {
        int dx = endX - x, dy = endY - y;
        int n = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        for (int i = 0; i <= n; i++)
            Rect(x + (int)Math.Round(dx * i / (double)n), y + (int)Math.Round(dy * i / (double)n), 1, 1, ink);
    }

    public void Oval(int cx, int cy, int rx, int ry, uint color)
    {
        for (int y = -ry; y <= ry; y++)
        {
            int w = (int)Math.Sqrt(rx * rx * (1 - y * y / ((ry + .25) * (ry + .25))));
            Rect(cx - w, cy + y, 2 * w + 1, 1, color);
        }
    }

    // Scan a polygon at pixel centres so adjacent faces share the same edge.
    public void Shape(uint color, params (int X, int Y)[] points)
    {
        Span<int> crossings = stackalloc int[points.Length];
        int bottom = points.Max(a => a.Y);
        for (int y = points.Min(a => a.Y); y < bottom; y++)
        {
            int count = 0;
            var a = points[^1];
            foreach (var b in points)
            {
                if ((a.Y > y) != (b.Y > y))
                    crossings[count++] = (int)Math.Floor(.5 + a.X + (y + .5 - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                a = b;
            }
            crossings[..count].Sort();
            for (int j = 0; j < count; j += 2)
                Rect(crossings[j], y, crossings[j + 1] - crossings[j], 1, color);
        }
    }

    public void Spruce(int x, int ground, int h, uint dark, uint light, bool frost = false)
    {
        Rect(x, ground - h, 1, h, dark);
        for (int i = 0; i < 4; i++)
        {
            int top = ground - h + i * h / 6;
            int span = Math.Max(2, h * (i + 3) / 30);
            int depth = h / 4 + i;
            for (int row = 1; row <= depth; row++)
            {
                int w = row * span / depth;
                Rect(x - w, top + row, 2 * w + 1, 1, dark);
                if (row < depth) Rect(x - w, top + row, w + 1, 1, light);
                if (frost && row < depth - 1) Rect(x - w, top + row, Math.Min(w + 1, 2), 1, 0xACCAE6);
            }
            Rect(x - span, top + depth + 1, 2, 1, dark);
            Rect(x + span - 1, top + depth + 1, 2, 1, dark);
        }
    }
}

public partial class MainWindow
{
    bool VanillaArt => cfg.Fox.TextureSize==16;
    int ScenePosition(int offset) => VanillaArt ? offset & ~3 : offset;

    BitmapSource FoxPose(FoxSave fox,bool awake=true,int look=0,int wag=0,bool blink=false) =>
        VanillaArt ? Camp.VanillaFox(fox,awake,look,wag,blink) : Camp.Portrait(fox,awake,look,wag,blink);

    BitmapSource FoxTexture(BitmapSource bitmap) => FoxTextures.Render(bitmap,cfg.Fox.TextureSize);

    Image FoxScene(BitmapSource bitmap)
    {
        var texture=FoxTexture(bitmap);
        int scale=64/cfg.Fox.TextureSize;
        var image = Sharp(texture, texture.PixelWidth * scale);
        image.Height = texture.PixelHeight * scale;
        image.SnapsToDevicePixels = true;
        image.UseLayoutRounding = true;
        return image;
    }
}
