using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Diagnostics;
using System.Windows.Automation;
namespace LauncherLab;

public partial class MainWindow
{
    static void Open(string uri)
    {
        try
        {
            if (Uri.TryCreate(uri, UriKind.Absolute, out var link) && link.Scheme == "https")
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch (Exception e) { MessageBox.Show("Не удалось открыть приложение.\n" + e.Message); }
    }

    static Image DuoIcon(){
        var pixels=new Pixels(18,18);
        void Player(int x,int y,uint hair,uint fringe,uint skin,uint shirt,uint trim){
            void R(int a,int b,int w,int h,uint color)=>pixels.Rect(x+a,y+b,w,h,color);
            const uint edge=0x171629;
            R(1,0,9,10,edge);R(0,9,11,5,edge);
            R(2,1,7,7,skin);R(2,1,7,2,hair);R(2,2,2,2,hair);
            R(3,1,4,1,fringe);R(6,3,3,1,hair);
            R(3,5,5,1,0xfff5df);R(4,5,1,1,edge);R(7,5,1,1,edge);
            R(4,7,3,1,0xb05e46);R(1,10,9,3,shirt);R(2,10,7,1,trim);
            R(4,9,3,2,skin);R(5,11,1,1,trim);
            R(2,12,1,1,trim);R(8,12,1,1,trim);
        }
        Player(7,0,0x9c4527,0xffb453,0xffc28a,0x9553bc,0xe29fff);
        Player(0,4,0x4c2933,0x946041,0xe9a475,0x087d99,0x64f5ef);
        return Sharp(pixels.Image(),32);
    }
    void Home()
    {
        sceneKey = CurrentScene;
        var view = new Image { Source = Landscape.Get(Phase == "Ночь", Phase == "День", Season), Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(view, BitmapScalingMode.NearestNeighbor);
        Page.Children.Add(view);
        SkyDecor();
        AnimateScene();
        WeatherLayer();
        bool small = cfg.Compact;
        int width = small ? 88 : 252, left = width + 36;
        var shade = new LinearGradientBrush(Cast("CB091122"), Cast("00091122"), 0);
        static Color Cast(string hex) => ((SolidColorBrush)C(hex)).Color;
        Page.Children.Add(new Border { Background = shade, Width = width + 420, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false });
        var rail = new StackPanel { Margin = new Thickness(12, 86, 12, 0) };
        var glass = panel.Clone();glass.Opacity=.96;
        var railBox = new Border { Child = rail, Width = width, Background = glass, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = surface, BorderThickness = new Thickness(0, 0, 2, 0) };
        Page.Children.Add(railBox);
        void Row(string name, string icon, Action click, bool selected = false)
        {
            var color = selected ? onAccent : ink;
            var content = Line();
            bool duo=icon=="duo";
            UIElement glyph = duo?DuoIcon():icon=="home"?ItemArt(23,32):icon is "chest" or "grass" or "crystal" ? Sprite(icon, 36) : Mark(icon, color);
            var slot = new Grid { Width = 42 };
            slot.Children.Add(glyph);
            content.Children.Add(slot);
            if (!small) content.Children.Add(Gap(duo?(FrameworkElement)new Viewbox{Child=Text(name,16,color),MaxWidth=151,StretchDirection=StretchDirection.DownOnly}:Text(name,16,color),8));
            var b = ButtonFor(content, click, name, selected ? accent : duo ? surface : Brushes.Transparent);
            if((!selected&&!duo)||!cfg.Carved)b.Style = (Style)FindResource("RailKey");
            b.Height = 44;
            b.HorizontalContentAlignment = small ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            b.Padding = new Thickness(small ? 0 : 9, 0, 0, 0);
            if(small)b.ToolTip = name;
            rail.Children.Add(Gap(b, 0, 1));
        }
        void Rule() => rail.Children.Add(Gap(new Border { Background = Light ? C("306280A3") : C("32FFFFFF"), Height = 2 }, 8, 13, 8, 13));
        Row("Главная", "home", () => Go(0), true);
        Row("Играть с другом", "duo", () => PlayTogether());
        Row("Мои сборки", "chest", () => Go(3));
        Row("Версии игры", "grass", () => Go(1));
        Row("Моды и шейдеры", "crystal", () => Go(2));
        Rule();
        Row("Друзья", "heart", () => Go(13));
        Row("Избранное", "star", () => Go(6));
        Row("Загрузки", "get", () => Go(5));
        Row("Статистика", "stats", () => Go(7));
        Rule();
        Row("Настройки", "cog", () => Go(4));
        Row(small ? "Развернуть меню" : "Свернуть меню", "menu", () => { cfg.Compact = !small; Save(); Go(0); });

        var title = new StackPanel();
        var lettering = new Grid();
        foreach (var (y, hex) in new[] { (7, "11142B"), (5, "505A78"), (3, "9FAAC0"), (0, "FFF9E8") })
        {
            var layer = Type("MINECRAFT", 48, C(hex));
            layer.RenderTransform = new TranslateTransform(0, y);
            lettering.Children.Add(layer);
        }
        title.Children.Add(lettering);
        title.Children.Add(Gap(Line(new Border { Background = accent, Width = 36, Height = 4 }, Gap(Type("JAVA EDITION", 16, Brushes.White), 12, 0, 12), new Border { Background = accent, Width = 36, Height = 4 }), 0, 9));
        Place(title, left, 119);
        var active = ActivePack;
        var group = new StackPanel();
        var row = new DockPanel();
        row.Children.Add(Gap(OfficialMode ? Sprite("grass", 54) : active == null ? Logo(54) : Sprite(PackIcon(active), 54), 0, 0, 14));
        var arrow = Mark("right", muted);
        DockPanel.SetDock(arrow, Dock.Right);
        row.Children.Add(arrow);
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(Type(OfficialMode ? "Minecraft Launcher" : active?.Name ?? "Новая сборка", 24, ink));
        labels.Children.Add(Gap(Text(OfficialMode ? "Официальный режим" : active == null ? "Выбери версию Java Edition" : active.Version + "  /  " + Loader(active), 16, muted), 0, 4));
        row.Children.Add(labels);
        var select = ButtonFor(row, () => { if (OfficialMode) ChooseMode(false); else if(active!=null)Manage(active);else Go(3); }, "Выбор сборки");
        select.Style = (Style)FindResource("RailKey");
        select.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        select.Height = 68;
        group.Children.Add(select);
        group.Children.Add(Gap(NickButton(),0,6));
        string action = running ? "Игра запущена" : OfficialMode ? "Открыть лаунчер" : active == null ? "Мои сборки" : Installed(active) ? "Играть" : "Скачать игру";
        var launch = ButtonFor(Line(Mark("play", onAccent), Gap(Type(action, 24, onAccent), 16)), () =>
        {
            if (OfficialMode) OpenOfficial();
            else if (active == null) Go(3);
            else RunGame(active, Installed(active));
        }, action, accent);
        if(Season=="Зима")launch.Tag="hero";launch.IsEnabled = !running;
        launch.Height = 64;
        if(active!=null&&!OfficialMode){
            var coop=ActionButton("С другом",()=>PlayTogether());
            coop.Height=64;coop.Width=140;
            launch.Width=232;
            if(running)launch.Content=Text("В игре",18,onAccent);
            else if(!Installed(active))launch.Content=Text("Скачать игру",18,onAccent);
            group.Children.Add(Gap(Line(launch,Gap(coop,10)),0,12));
        }else group.Children.Add(Gap(launch,0,12));
        if(active==null && !OfficialMode)
        {
            group.Children.Remove(select);
            var variants=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            variants.Children.Add(Gap(ActionButton("Версии игры",()=>Go(1)),0,0,4));
            variants.Children.Add(Gap(ActionButton("Файл .mrpack",ImportFile),4));
            group.Children.Add(Gap(variants,0,10));
        }
        var card = Glass(group, 428, 20);
        Place(card, left, 384);
        var last = Text("Все версии", 16, ink);
        var latest = ButtonFor(Line(Mark("get", Light?ink:accent, 1), Gap(last, 10)), () => Go(Busy ? 5 : 1), "Последний релиз и загрузки", surface);
        latest.Padding = new Thickness(14, 9, 14, 9);
        latest.MinHeight=42;
        Place(latest, left, 335);
        if (!running && !Busy && (!inspect || versions.Count > 0)) ShowLatest(last);
        else if (Busy) refreshJobs = () => last.Text = activeJob is { } task ? "Загрузки  /  " + (task.Percent < 0 ? "В работе" : $"{task.Percent:0}%") + "  /  В очереди " + pending.Count : "Загрузки завершены";
        refreshJobs?.Invoke();
        var stats = Line(Mark("clock", Light?ink:accent), Gap(Text(PlayTime(TotalPlayed), 16, ink), 10),
            Gap(new Border { Width = 2, Height = 20, Background = C("50FFFFFF") }, 16, 0, 16), Mark("folder", Light?ink:accent), Gap(Text("Сборок  " + cfg.Packs.Count(x=>!x.Standalone), 16, ink), 10));
        var details = ButtonFor(stats, () => Go(7), "Статистика игры", surface);
        details.Padding = new Thickness(18, 14, 18, 14);
        details.MinHeight=46;
        details.HorizontalAlignment = HorizontalAlignment.Right;
        details.VerticalAlignment = VerticalAlignment.Top;
        Page.Children.Add(Gap(details, 0, 566, 30));
    }
    void Place(FrameworkElement el, int x, int y)
    {
        el.HorizontalAlignment = HorizontalAlignment.Left;
        el.VerticalAlignment = VerticalAlignment.Top;
        Page.Children.Add(Gap(el, x, y));
    }
    Border Glass(UIElement content, int width, int pad) => new() { Child = content, Width = width, Padding = new Thickness(pad), Background = panel, BorderBrush = surface, BorderThickness = new Thickness(2) };

    async void ShowLatest(TextBlock target)
    {
        if (cfg.Lite && versions.Count == 0)
            return;
        try
        {
            await FetchVersions();
            string? id = versions.FirstOrDefault(x => x.type == "release").id;
            if (id != null)
                target.Text = "Последний релиз: " + id;
        }
        catch { /* The menu stays available offline. */ }
    }

    void AnimateScene()
    {
        var sky = new Canvas { IsHitTestVisible = false };
        Page.Children.Add(sky);
        if (AnimateWorld)
        {
            var rng = new Random(8);
            for (int i = 0; i < 38; i++)
            {
                var star = new Border { Width = 3, Height = 3, Background = C("FFF2BD") };
                Canvas.SetLeft(star, rng.Next(151, 372) * 3);
                Canvas.SetTop(star, (i < 22 && (Phase != "День") ? rng.Next(10, 52) : rng.Next(136, 181)) * 3);
                sky.Children.Add(star);
                star.BeginAnimation(OpacityProperty, new DoubleAnimation(.02, .85, TimeSpan.FromSeconds(.67 + rng.NextDouble() * 1.8))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                });
            }
        }
        var fire = Sharp(Camp.Fire(0), 72);
        Canvas.SetLeft(fire, 264 * 3);
        Canvas.SetTop(fire, 152 * 3);
        sky.Children.Add(fire);
        if (AnimateWorld)
        {
            var loop = new ObjectAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromMilliseconds(1080) };
            for (int f = 0; f < 9; f++)
                loop.KeyFrames.Add(new DiscreteObjectKeyFrame(Camp.Fire(f), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120 * f))));
            fire.BeginAnimation(Image.SourceProperty, loop);
        }
        PlaceFox(sky);
    }
}
