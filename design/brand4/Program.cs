using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using LauncherLab;
using System.Windows;

var src = Brand.Get();
int w = src.PixelWidth;
var pixels = new uint[w*w];
src.CopyPixels(pixels,w*4,0);
BitmapSource ToBitmap(int width, int height, uint[] colors) =>
    BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,colors,width*4);
uint[] Resize(int size)
{
    var dst = new uint[size*size];
    int Scale(int c) => (2*c+1)*w/(2*size);
    for (int i=0;i<dst.Length;++i)
        dst[i]=pixels[Scale(i%size)+Scale(i/size)*w];
    return dst;
}
byte[] Png(BitmapSource image)
{
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(image));
    using var file = new MemoryStream();
    encoder.Save(file);
    return file.ToArray();
}
File.WriteAllBytes("portal.png",Png(src));
int[] sizes=[16,24,32,48,64,128,256];
using(var icon=new BinaryWriter(File.Create("portal.ico")))
{
    icon.Write((ushort)0);
    icon.Write((ushort)1);
    icon.Write((ushort)sizes.Length);
    int offset=6+sizes.Length*16;
    var encoded=new List<byte[]>();
    foreach(int size in sizes)
    {
        byte[] image=Png(ToBitmap(size,size,Resize(size)));
        encoded.Add(image);
        icon.Write((byte)(size%256));
        icon.Write((byte)(size%256));
        icon.Write((byte)0);
        icon.Write((byte)0);
        icon.Write((ushort)1);
        icon.Write((ushort)32);
        icon.Write(image.Length);
        icon.Write(offset);
        offset+=image.Length;
    }
    foreach(var item in encoded) icon.Write(item);
}
using (var f=File.OpenRead("portal.ico"))
{
    var decoded=new IconBitmapDecoder(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
    foreach(var frame in decoded.Frames)
    {
        int size=frame.PixelWidth;
        var check=new uint[size*size];
        frame.CopyPixels(check,size*4,0);
        Console.WriteLine($"{size}: {frame.Format} {(Resize(size).SequenceEqual(check)?"match":"failed")}");
    }
}
const int width=980,height=700;
var proof=new uint[width*height];
for(int row=0; row<2; ++row)
{
    Array.Fill(proof,row==0 ? 0xFF101523u:0xFFEEF1F6u,row*height/2*width,height/2*width);
    int x=20,center=row*height/2+height/4;
    foreach (int size in new[]{288,144,72,48,32,24,16,128})
    {
        var stamp=Resize(size);
        var y=center-size/2;
        for(int i=0;i<stamp.Length;i++)
            if(stamp[i]!=0)
                proof[x+i%size+(y+i/size)*width]=stamp[i];
        x+=size+25;
    }
}
File.WriteAllBytes("proof.png",Png(ToBitmap(width,height,proof)));
