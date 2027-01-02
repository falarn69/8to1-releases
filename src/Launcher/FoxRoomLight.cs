namespace LauncherLab;

internal sealed partial class Pixels
{
    // Darken the actual boards or rug beneath the object, preserving the grain.
    public void Contact(int cx, int cy, int rx, int ry)
    {
        for (int y = Math.Max(0, cy - ry); y <= Math.Min(height - 1, cy + ry); y++)
        for (int x = Math.Max(0, cx - rx); x <= Math.Min(width - 1, cx + rx); x++)
        {
            double u = (x - cx) / (rx + .5);
            double v = (y - cy) / (ry + .5);
            double distance = u*u + v*v;
            if (distance > 1) continue;
            int index = y*width + x;
            double density = distance < .52 ? .67 : .37;
            if (data[index] == 0) TintPixel(x, y, 0x170F28, density);
            else data[index] = Mix(data[index], 0x170F28, density) | 0xff000000;
        }
    }

    public void WindowLight(bool dawn, bool night, bool wet)
    {
        int unit = width / 112;
        uint tint = wet ? 0x647BA2u : dawn ? 0xFFC085u : night ? 0x837BDAu : 0xFFE6A7u;
        for (int y = 44*unit; y < height-2*unit; y++)
        {
            double falloff = 1 - (y-44*unit)/(32.0*unit);
            int spread = (y-44*unit)/3;
            int left = width/2 - 22*unit - spread;
            int right = width - left;
            for (int x = left; x < right; x++)
            {
                double edge = Math.Min(1, Math.Min(x-left,right-x)/(6.0*unit));
                double brightness = wet ? .08 : dawn ? .30 : night ? .11 : .17;
                int index = y*width+x;
                data[index] = Mix(data[index], tint, brightness*edge*falloff) | 0xff000000;
            }
        }
    }
}

public partial class MainWindow
{
    void LightRoom(Pixels room, FoxSave fox)
    {
        int scale = VanillaArt ? 4 : 2;
        room.WindowLight(Phase=="Рассвет", Phase=="Ночь", cfg.Weather is "Гроза" or "Дождь");
        for (int side=0; side<2; side++)
        {
            int item = fox.Furnishing(side==1);
            int x = fox.AnchorX(side)/scale;
            int y = fox.AnchorY(side)/scale;
            if (item == Hearth && !fox.FireOff) room.Glow(x,y-20/scale,92/scale,0xFF732D,.57);
            if (item == Aquarium) room.Glow(x,y-40/scale,76/scale,0x40DEF7,.30);
        }
    }

    // Keep toys on the free strip in front of the furniture, even after rearranging.
    static int ToyPosition(FoxSave fox)
    {
        int best = 292;
        int bestScore = int.MinValue;
        for (int x=136; x<=312; x+=4)
        {
            int clearance = Math.Abs(x-fox.AnchorX(2)) - (fox.HasBed ? 72 : 64);
            for (int i=0; i<2; i++)
            {
                if (fox.Furnishing(i==1)==EmptySlot || fox.AnchorY(i)<252) continue;
                clearance = Math.Min(clearance,Math.Abs(x-fox.AnchorX(i))-52);
            }
            int score = 10*Math.Min(8,clearance) - Math.Abs(x-304);
            if (score > bestScore) { bestScore=score; best=x; }
        }
        return best;
    }

    void AddFloorToy(System.Windows.Controls.Canvas room, FoxSave fox)
    {
        if (fox.RoomToy == 0) return;
        int size = VanillaArt ? 10 : 16;
        int unit = VanillaArt ? 4 : 2;
        var layer = new Pixels(size+4,size+2);
        layer.Contact(size/2+2,size-1,size/2+1,VanillaArt ? 1 : 2);
        var toy = VanillaArt ? VanillaIcons.Toy(fox.RoomToy) : VanillaIcons.Find(49+fox.RoomToy);
        toy.Stamp(layer,2,0,1);
        var image = FoxScene(layer.Image());
        image.IsHitTestVisible = false;
        int x = ToyPosition(fox);
        int floor = Math.Abs(x-fox.AnchorX(2)) < 88 && fox.AnchorY(2)>240 ? 284 : 272;
        System.Windows.Controls.Canvas.SetLeft(image,x-unit*(size/2+2));
        System.Windows.Controls.Canvas.SetTop(image,floor-unit*(size-1));
        room.Children.Add(image);
    }
}
