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

    void Home()
    {
        sceneKey = CurrentScene;
        var view = new Image { Source = Landscape.Get(Phase == "Ночь", Phase == "День", Season), Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(view, BitmapScalingMode.NearestNeighbor);
        Page.Children.Add(view);
        AnimateScene();
        WeatherLayer();
        bool small = cfg.Compact;
        int width = small ? 88 : 238, left = width + 36;
        var shade = new LinearGradientBrush(Cast("CB091122"), Cast("00091122"), 0);
        static Color Cast(string hex) => ((SolidColorBrush)C(hex)).Color;
        Page.Children.Add(new Border { Background = shade, Width = width + 420, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false });
        var rail = new StackPanel { Margin = new Thickness(12, 86, 12, 0) };
        var glass = Light ? C("E8E8F4FF") : C("E6192034");
        var railBox = new Border { Child = rail, Width = width, Background = glass, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = C("36CCDFFF"), BorderThickness = new Thickness(0, 0, 2, 0) };
        Page.Children.Add(railBox);
        void Row(string name, string icon, Action click, bool selected = false)
        {
            var color = selected ? onAccent : Light ? ink : Brushes.White;
            var content = Line();
            UIElement glyph = icon is "chest" or "grass" or "crystal" ? Sprite(icon, 36) : Mark(icon, color);
            var slot = new Grid { Width = 42 };
            slot.Children.Add(glyph);
            content.Children.Add(slot);
            if (!small) content.Children.Add(Gap(Text(name, 16, color), 8));
            var b = ButtonFor(content, click, name, selected ? accent : Brushes.Transparent);
            b.Style = (Style)FindResource("RailKey");
            b.Height = 52;
            b.HorizontalContentAlignment = small ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            b.Padding = new Thickness(small ? 0 : 8, 0, 0, 0);
            b.ToolTip = name;
            rail.Children.Add(Gap(b, 0, 2));
        }
        void Rule() => rail.Children.Add(Gap(new Border { Background = Light ? C("306280A3") : C("32FFFFFF"), Height = 2 }, 8, 13, 8, 13));
        Row("Главная", "home", () => Go(0), true);
        Row("Мои сборки", "chest", () => Go(3));
        Row("Версии игры", "grass", () => Go(1));
        Row("Моды и шейдеры", "crystal", () => Go(2));
        Rule();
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
        var arrow = Mark("right", C("CCD8E9"));
        DockPanel.SetDock(arrow, Dock.Right);
        row.Children.Add(arrow);
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(Type(OfficialMode ? "Minecraft Launcher" : active?.Name ?? "Новая сборка", 24, Brushes.White));
        labels.Children.Add(Gap(Text(OfficialMode ? "Официальный режим" : active == null ? "Выбери версию Java Edition" : active.Version + "  /  " + Loader(active), 16, C("C2CFDF")), 0, 4));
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
        launch.IsEnabled = !running;
        launch.Height = 64;
        group.Children.Add(Gap(launch, 0, 12));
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
        var last = Text("Все версии", 16, C("DFE7F6"));
        var latest = ButtonFor(Line(Mark("get", accent, 1), Gap(last, 10)), () => Go(Busy ? 5 : 1), "Последний релиз и загрузки", C("BF101B30"));
        latest.Padding = new Thickness(14, 9, 14, 9);
        latest.Style = (Style)FindResource("RailKey");
        Place(latest, left, 335);
        if (!running && !Busy && (!inspect || versions.Count > 0)) ShowLatest(last);
        else if (Busy) refreshJobs = () => last.Text = activeJob is { } task ? "Загрузки  /  " + (task.Percent < 0 ? "В работе" : $"{task.Percent:0}%") + "  /  В очереди " + pending.Count : "Загрузки завершены";
        refreshJobs?.Invoke();
        var stats = Line(Mark("clock", accent), Gap(Text(PlayTime(TotalPlayed), 16, Brushes.White), 10),
            Gap(new Border { Width = 2, Height = 20, Background = C("50FFFFFF") }, 16, 0, 16), Mark("folder", accent), Gap(Text("Сборок  " + cfg.Packs.Count(x=>!x.Standalone), 16, Brushes.White), 10));
        var details = ButtonFor(stats, () => Go(7), "Статистика игры", C("E010192C"));
        details.Padding = new Thickness(18, 14, 18, 14);
        details.Style = (Style)FindResource("RailKey");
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
    Border Glass(UIElement content, int width, int pad) => new() { Child = content, Width = width, Padding = new Thickness(pad), Background = C("E610192C"), BorderBrush = C("507889A9"), BorderThickness = new Thickness(2) };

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
        var fox = Sharp(Camp.Fox(false), 120);
        var pet = new Button
        {
            Content = fox,
            Height = 120,
            Width = 120,
            Cursor = System.Windows.Input.Cursors.Hand,
            Style = (Style)FindResource("Pet"),
            ToolTip = "Погладить лису"
        };
        AutomationProperties.SetName(pet, "Погладить лису");
        pet.HorizontalAlignment = HorizontalAlignment.Left;
        pet.VerticalAlignment = VerticalAlignment.Top;
        Page.Children.Add(Gap(pet, 293 * 3, 146 * 3));
        var heart = Mark("heart", C("FF6859"));
        heart.Opacity = 0;
        Canvas.SetLeft(heart, 917);
        Canvas.SetTop(heart, 460);
        sky.Children.Add(heart);
        pet.Click += async (_, _) =>
        {
            if (!pet.IsEnabled)
                return;
            Sound(true);
            pet.IsEnabled = false;
            fox.Source = Camp.Fox(true);
            heart.Opacity = 1;
            if (AnimateWorld)
                heart.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(459, 425, TimeSpan.FromMilliseconds(850)));
            await Task.Delay(900);
            heart.Opacity = 0;
            fox.Source = Camp.Fox(false);
            pet.IsEnabled = true;
        };
    }
}


