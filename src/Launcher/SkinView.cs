using System.Buffers.Binary;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
namespace LauncherLab;

public partial class MainWindow
{
    // Persist only the decoded pixels in the local profile.
    Grid SkinFace(byte[]? icon = null)
    {
        var pic = BitmapSource.Create(64, 64, 96, 96, PixelFormats.Bgra32, null, icon ?? previewPixels ?? PilotSkin(), 256);
        var face = new Grid { Width = 28, Height = 28 };
        foreach (int x in (icon != null || outerLayer) ? new[] { 8, 40 } : new[] { 8 })
        {
            var layer = new Image { Source = new CroppedBitmap(pic, new Int32Rect(x, 8, 8, 8)), Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(layer, BitmapScalingMode.NearestNeighbor);
            face.Children.Add(layer);
        }
        return face;
    }
    byte[]? previewPixels;
    bool thinArms, outerLayer = true;
    double skinAngle = -24;

    static byte[] ReadSkin(string file)
    {
        using var stream = File.OpenRead(file);
        return DecodeSkin(stream);
    }

    static byte[] DecodeSkin(Stream stream)
    {
        Span<byte> header = stackalloc byte[24];
        if (stream.Length is < 24 or > 1048576) throw new InvalidDataException("Выбери PNG до 1 МБ.");
        stream.ReadExactly(header);
        if (!header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
           !header[12..16].SequenceEqual("IHDR"u8) || BinaryPrimitives.ReadUInt32BigEndian(header[16..]) != 64 ||
           BinaryPrimitives.ReadUInt32BigEndian(header[20..]) is not (32 or 64))
            throw new InvalidDataException("Нужен скин PNG размером 64 × 64 или 64 × 32.");
        stream.Position = 0;
        var src = new PngBitmapDecoder(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
        if (src.PixelWidth != 64 || src.PixelHeight is not (32 or 64)) throw new InvalidDataException("Размер скина должен быть 64 × 64 или 64 × 32.");
        var pixels = new byte[64 * 64 * 4];
        new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 256, 0);
        if (src.PixelHeight == 32)
        {
            foreach (var (u, dest) in new[] { (0,16), (40,32) })
            {
                for (int y=0;y<16;y++)
                for (int x=0;x<16;x++)
                {
                    if (y<4 && (x<4 || x>=12)) continue;
                    int origin = y>=4 && x<12 ? 11-x : x/4*4+3-x%4;
                    Buffer.BlockCopy(pixels, ((16+y)*64+u+origin)*4, pixels, ((48+y)*64+dest+x)*4, 4);
                }
            }
            if (Enumerable.Range(0,512).All(i => pixels[(i/32*64+32+i%32)*4+3] == 255))
                for (int y=0;y<16;y++) Array.Clear(pixels,(64*y+32)*4,128);
        }
        return pixels;
    }

    static byte[] PilotSkin()
    {
        var data = new byte[64 * 64 * 4];
        void Fill(int x, int y, int w, int h, uint rgb)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++)
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4 * (j * 64 + i)), 0xff000000 | rgb);
        }
        const uint navy = 0x20334e, denim = 0x385877, orange = 0xfd8633, gold = 0xffbb60, light = 0xe6fbff, blue = 0x46dfeb;
        Fill(0, 0, 32, 16, denim); Fill(0, 9, 32, 6, navy);
        Fill(8, 9, 8, 5, 0x0f2239); Fill(9, 10, 6, 3, 0x23687b);
        Fill(10, 11, 1, 2, blue); Fill(13, 11, 1, 2, blue);
        Fill(32, 0, 32, 8, orange); Fill(32, 8, 32, 1, gold); Fill(39, 9, 10, 1, orange);
        Fill(37, 10, 2, 4, orange); Fill(49, 10, 2, 4, orange);
        Fill(16, 16, 24, 16, orange); Fill(16, 20, 24, 2, gold); Fill(16, 30, 24, 2, navy);
        Fill(23, 20, 2, 10, denim); Fill(20, 23, 2, 2, light); Fill(26, 23, 2, 2, blue);
        Fill(24, 36, 7, 9, navy); Fill(25, 37, 5, 6, denim); Fill(26, 39, 3, 2, blue);
        foreach (var (x, y) in new[] { (40, 16), (32, 48) })
        {
            Fill(x, y, 16, 16, orange); Fill(x, y + 5, 16, 2, gold);
            Fill(x, y + 12, 16, 4, navy); Fill(x, y + 11, 16, 1, light);
        }
        foreach (var (x, y) in new[] { (0, 16), (16, 48) })
        {
            Fill(x, y, 16, 16, denim); Fill(x, y + 9, 16, 1, navy);
            Fill(x + (x == 0 ? 7 : 4), y + 4, 1, 11, 0x293f5d); Fill(x + 5, y + 7, 2, 2, 0x527699);
            Fill(x, y + 11, 16, 1, orange); Fill(x, y + 12, 16, 4, navy); Fill(x, y + 15, 16, 1, 0x142137);
        }
        return data;
    }

    FrameworkElement Portrait(byte[] pixels,int height,bool slim=false)
    {
        if(cfg.Lite)
        {
            var face=SkinFace(pixels);
            face.Height=face.Width=Math.Min(height,84);
            return face;
        }
        var view=new Viewport3D { Width=height*.72,Height=height,IsHitTestVisible=false,
            Camera=new OrthographicCamera(new(0,21,72),new(0,-5,-72),new(0,1,0),26) };
        view.Children.Add(new ModelVisual3D {Content=SkinModel(pixels,slim,true),
            Transform=new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),-22))});
        return view;
    }

    static Model3DGroup SkinModel(byte[] pixels, bool slim, bool outer)
    {
        var group = new Model3DGroup();
        group.Children.Add(new AmbientLight(Color.FromRgb(175, 175, 175)));
        group.Children.Add(new DirectionalLight(Colors.White, new Vector3D(.4, -.7, -1)));
        void Cuboid(double x, double y, int w, int h, int d, int u, int v, double pad = 0)
        {
            double l = x - w * .5 - pad, r = x + w * .5 + pad, b = y - pad, t = y + h + pad, f = d * .5 + pad, k = -f;
            void Face(int left, int top, int width, int height, Point3D a, Point3D z, Point3D c, Point3D e)
            {
                // Expand each texel before WPF filters the 3D surface.
                const int scale = 12;
                int stride = width * scale * 4;
                byte[] bitmap = new byte[stride * height * scale];
                bool visible = false;
                for (int j = 0; j < height * scale; j++) for (int i = 0; i < width * scale; i++)
                {
                    int src = ((top + j / scale) * 64 + left + i / scale) * 4, dst = j * stride + i * 4;
                    pixels.AsSpan(src, 4).CopyTo(bitmap.AsSpan(dst));
                    if (pad == 0) bitmap[dst + 3] = 255;
                    visible |= bitmap[dst + 3] > 0;
                }
                if (!visible) return;
                var texture = BitmapSource.Create(width * scale, height * scale, 96, 96, PixelFormats.Bgra32, null, bitmap, stride);
                var mesh = new MeshGeometry3D
                {
                    Positions = new() { a, z, c, e },
                    TriangleIndices = new() { 0, 1, 2, 0, 2, 3 },
                    TextureCoordinates = new() { new(0, 1), new(1, 1), new(1, 0), new(0, 0) }
                };
                group.Children.Add(new GeometryModel3D(mesh, new DiffuseMaterial(new ImageBrush(texture))));
            }
            Face(u + d, v + d, w, h, new(l, b, f), new(r, b, f), new(r, t, f), new(l, t, f));
            Face(u + 2 * d + w, v + d, w, h, new(r, b, k), new(l, b, k), new(l, t, k), new(r, t, k));
            Face(u, v + d, d, h, new(l, b, k), new(l, b, f), new(l, t, f), new(l, t, k));
            Face(u + d + w, v + d, d, h, new(r, b, f), new(r, b, k), new(r, t, k), new(r, t, f));
            Face(u + d, v, w, d, new(l, t, f), new(r, t, f), new(r, t, k), new(l, t, k));
            Face(u + d + w, v, w, d, new(l, b, k), new(r, b, k), new(r, b, f), new(l, b, f));
        }
        int arm = slim ? 3 : 4;
        double side = 4 + arm * .5;
        Cuboid(0, 24, 8, 8, 8, 0, 0);
        Cuboid(0, 12, 8, 12, 4, 16, 16);
        Cuboid(-side, 12, arm, 12, 4, 40, 16); Cuboid(side, 12, arm, 12, 4, 32, 48);
        Cuboid(-2, 0, 4, 12, 4, 0, 16); Cuboid(2, 0, 4, 12, 4, 16, 48);
        if (outer)
        {
            Cuboid(0, 24, 8, 8, 8, 32, 0, .5); Cuboid(0, 12, 8, 12, 4, 16, 32, .25);
            Cuboid(-side, 12, arm, 12, 4, 40, 32, .25); Cuboid(side, 12, arm, 12, 4, 48, 48, .25);
            Cuboid(-2, 0, 4, 12, 4, 0, 32, .25); Cuboid(2, 0, 4, 12, 4, 0, 48, .25);
        }
        group.Freeze();
        return group;
    }

    void RestoreSkin()
    {
        cfg.Wardrobe = (cfg.Wardrobe ?? []).Where(x=>x?.Pixels is {Length:16384} && !string.IsNullOrWhiteSpace(x.Name)).DistinctBy(x=>x.Key).Take(48).ToList();
        cfg.SkinStars ??= [];
        previewPixels = cfg.Skin is { Length: 16384 } ? cfg.Skin : null;
        thinArms = cfg.Slim;
        outerLayer = cfg.Outer;
    }

    void SkinPreview()
    {
        Action redraw = () => {};
        var page = Screen("Скины", Line(ActionButton("Библиотека", () => Wardrobe(redraw)),
            Gap(ActionButton("Ely.by", () => ElyDialog(redraw)), 8),
            Gap(ActionButton("В игру", SkinTarget, true), 8)));
        var view = new Viewport3D { Camera = new OrthographicCamera(new(0, 27, 72), new(0, -11, -72), new(0, 1, 0), 46) };
        var turn = new AxisAngleRotation3D(new Vector3D(0, 1, 0), skinAngle);
        var model = new ModelVisual3D { Transform = new RotateTransform3D(turn) };
        view.Children.Add(model);
        var area = new Grid { Width = 532, Height = 448, Background = new LinearGradientBrush(Color.FromRgb(31, 53, 81), Color.FromRgb(13, 24, 46), 90) };
        area.Children.Add(new System.Windows.Shapes.Ellipse { Width = 234, Height = 42, Fill = C("8607111E"), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 18) });
        area.Children.Add(view);
        double start = 0;
        area.MouseLeftButtonDown += (_, e) => { start = e.GetPosition(area).X; area.CaptureMouse(); };
        area.MouseMove += (_, e) =>
        {
            if (!area.IsMouseCaptured) return;
            var x = e.GetPosition(area).X;
            turn.Angle = skinAngle = (skinAngle + (x - start) * .8) % 360;
            start = x;
        };
        area.MouseLeftButtonUp += (_, _) => area.ReleaseMouseCapture();
        var tools = new StackPanel { Width = 452, Height = 396 };
        page.Children.Add(Line(area, Gap(Box(tools, 26), 16)));
        void Draw()
        {
            if (cfg.Skin != previewPixels || cfg.Slim != thinArms || cfg.Outer != outerLayer)
            {
                cfg.Skin = previewPixels; cfg.Slim = thinArms; cfg.Outer = outerLayer;
                Save();
            }
            model.Content = SkinModel(previewPixels ?? PilotSkin(), thinArms, outerLayer);
            tools.Children.Clear();
            tools.Children.Add(Type(cfg.Nickname + (previewPixels == null ? "  /  Пилот" : "  /  Скин"), 24));
            tools.Children.Add(Gap(Text("Зажми левую кнопку мыши и вращай модель.", 16, muted), 0, 10, 0, 23));
            tools.Children.Add(Text("Модель рук"));
            tools.Children.Add(Gap(Line(ActionButton("Обычные", () => { thinArms = false; Draw(); }, !thinArms),
                Gap(ActionButton("Тонкие", () => { thinArms = true; Draw(); }, thinArms), 10)), 0, 10, 0, 12));
            tools.Children.Add(Line(ActionButton(outerLayer ? "Второй слой  /  Вкл" : "Второй слой  /  Выкл", () => { outerLayer = !outerLayer; Draw(); }),
                Gap(ActionButton("Анфас", () => turn.Angle = skinAngle = 0), 10)));
            tools.Children.Add(Gap(new Border { Height = 2, Background = surface }, 0, 24, 0, 21));
            void Choose()
            {
                var open = new Microsoft.Win32.OpenFileDialog { Title = "Скин 64 × 64 или 64 × 32", Filter = "PNG|*.png" };
                if (open.ShowDialog(this) != true) return;
                try { RememberSkin(Path.GetFileNameWithoutExtension(open.FileName), ReadSkin(open.FileName)); Draw(); }
                catch (Exception ex) { Notice("Не удалось открыть скин", ex is InvalidDataException ? ex.Message : "Проверь, что выбран PNG размером 64 × 64 или 64 × 32."); }
            }
            tools.Children.Add(Line(ActionButton("Открыть PNG", Choose, true), Gap(ActionButton("Сбросить", () =>
            {
                previewPixels = null; thinArms = false; outerLayer = true; turn.Angle = skinAngle = -24; Draw();
            }), 10)));
            tools.Children.Add(Gap(Text("PNG 64 × 64 или 64 × 32  /  до 1 МБ\nДля сборки нажми «В игру».", 16, muted), 0, 15));
        }
        redraw = Draw;
        Draw();
    }
}
