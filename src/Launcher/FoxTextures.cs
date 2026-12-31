using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LauncherLab;

public sealed partial class FoxSave
{
    int textureSize=32;
    public int TextureSize
    {
        get => textureSize;
        set => textureSize=value is 16 or 64 ? value : 32;
    }
}

internal static class FoxTextures
{
    // One tile covers 64 WPF units. Scale the bitmap, never the positions or hit targets.
    internal static BitmapSource Render(BitmapSource original,int size)
    {
        if(size!=64)return original;
        int w=original.PixelWidth,h=original.PixelHeight;
        var pixels=new uint[w*h];
        original.CopyPixels(pixels,w*4,0);
        int width=w*2, height=h*2;
        var result=new uint[width*height];
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int i=y*w+x;
            uint center=pixels[i];
            uint up=y>0?pixels[i-w]:center, down=y+1<h?pixels[i+w]:center;
            uint left=x>0?pixels[i-1]:center, right=x+1<w?pixels[i+1]:center;
            int dest=y*2*width+x*2;
            bool corner=up!=down && left!=right;
            uint nw=corner && left==up ? left : center;
            uint ne=corner && right==up ? right : center;
            uint sw=corner && left==down ? left : center;
            uint se=corner && right==down ? right : center;
            result[dest]=Finish(nw,up,left,1,x*2,y*2);
            result[dest+1]=Finish(ne,up,ne,1,x*2+1,y*2);
            result[dest+width]=Finish(sw,down,sw,-1,x*2,y*2+1);
            result[dest+width+1]=Finish(se,down,right,-1,x*2+1,y*2+1);
        }
        var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,result,width*4);
        image.Freeze();
        return image;
    }

    static int Light(uint color) => (int)(((color>>16)&255)*3+((color>>8)&255)*5+(color&255)*2)/10;

    static uint Finish(uint pixel,uint vertical,uint side,int direction,int x,int y)
    {
        if((pixel>>24)!=255)return pixel;
        int level=Light(pixel);
        int bevel=Math.Max(Math.Abs(level-Light(vertical)),Math.Abs(level-Light(side)));
        int delta=direction*Math.Min(16,bevel/5);
        // Stable short streaks in wood, flecks in foliage and small glints on water.
        int r=(int)((pixel>>16)&255),g=(int)((pixel>>8)&255),b=(int)(pixel&255);
        int grain=((x/3*7919+y*5347)^(y*17+x/5))&31;
        if(r>g+18 && g>b && level>50)delta+=grain switch {<3=>7,>28=>-7,_=>0};
        else if(g>r+18 && g>b && (x*23+y*19)%17==0)delta+=13;
        else if(b>r+25 && g>r+30 && level>75 && grain==1)delta+=9;
        if(delta==0)return pixel;
        uint Shift(int value)=>(uint)Math.Clamp(value+delta,0,255);
        return 0xFF000000u | Shift(r)<<16 | Shift(g)<<8 | Shift(b);
    }
}
