using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
namespace LauncherLab;

public partial class MainWindow
{
    bool AnimateWorld => !cfg.Lite && !inspect && !running;
    string sceneKey = "";
    string Phase => cfg.Sky == "Авто" ? DateTime.Now.Hour switch { < 6 or >= 22 => "Ночь", < 9 or >= 17 => "Закат", _ => "День" } : cfg.Sky;
    string Season => cfg.Season == "Авто" ? DateTime.Now.Month switch { 12 or <= 2 => "Зима", <= 5 => "Весна", <= 8 => "Лето", _ => "Осень" } : cfg.Season;
    string CurrentScene => Phase + cfg.Weather + Season + running;
    void WorldOptions()
    {
        var d = Dialog("Пейзаж", 720);
        void Picker(string name, string[] values, string value, Action<string> set)
        {
            d.Children.Add(Gap(Text(name, 16, muted), 0, 8, 0, 9));
            var buttons = Line();
            foreach (var v in values)
                buttons.Children.Add(Gap(ActionButton(v, () => { set(v); Save(); Go(current); WorldOptions(); }, v == value), 0, 0, 9));
            d.Children.Add(Gap(buttons, 0, 0, 0, 12));
        }
        Picker("Время суток  /  Авто по часам компьютера", ["Авто", "День", "Закат", "Ночь"], cfg.Sky, v => cfg.Sky = v);
        Picker("Погода в меню", ["Ясно", "Дождь", "Снег", "Гроза"], cfg.Weather, v => cfg.Weather = v);
        Picker("Время года", ["Авто", "Весна", "Лето", "Осень", "Зима"], cfg.Season, v => cfg.Season = v);
        d.Children.Add(Gap(ActionButton("Готово", Dismiss, true), 0, 12));
    }
    void InstallCursor()
    {
        static Cursor LoadPointer(string name)
        {
            using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + name + ".cur")).Stream;
            return new Cursor(stream);
        }
        var arrow = LoadPointer("Rift");
        var hover = LoadPointer("Hover");
        var press = LoadPointer("Press");
        AddHandler(Mouse.QueryCursorEvent, new QueryCursorEventHandler((_, e) =>
        {
            if (e.Cursor == Cursors.IBeam || e.Cursor == Cursors.Wait || e.Cursor == Cursors.AppStarting)
                return;
            bool action = e.Cursor == Cursors.Hand;
            for (var item = e.OriginalSource as DependencyObject; item != null; item = item is Visual ? VisualTreeHelper.GetParent(item) : LogicalTreeHelper.GetParent(item))
            {
                if (item is TextBox) { e.Cursor = Cursors.IBeam; e.Handled = true; return; }
                if (item is System.Windows.Controls.Primitives.ButtonBase or System.Windows.Controls.Primitives.Thumb or Slider or ComboBoxItem or ListBoxItem)
                {
                    action = ((UIElement)item).IsEnabled;
                    break;
                }
            }
            e.Cursor = action ? (Mouse.LeftButton == MouseButtonState.Pressed ? press : hover) : arrow;
            e.Handled = true;
        }), true);
        PreviewMouseLeftButtonDown += (_, _) => Mouse.UpdateCursor();
        PreviewMouseLeftButtonUp += (_, _) => Mouse.UpdateCursor();
        Closed += (_, _) => { arrow.Dispose(); hover.Dispose(); press.Dispose(); };
    }
    void WeatherLayer()
    {
        bool move = AnimateWorld, wet = cfg.Weather != "Ясно", snow = cfg.Weather == "Снег";
        var sky = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        Page.Children.Add(sky);
        if (wet) sky.Children.Add(new Border { Width = 1152, Height = 648, Background = C(snow ? "244780BF" : cfg.Weather == "Гроза" ? "72132546" : "4F183254") });
        var rng = new Random(810);
        for (int i = 0; i < 5; i++)
        {
            var cloud = new Canvas { Opacity = Phase == "Ночь" ? .14 : .24 };
            var color = C(wet ? "7084A5" : "FFF6E5");
            for (int j = 0; j < 7; j++)
            {
                var h = rng.Next(1, 6) * 3;
                var part = new Border { Width = rng.Next(10, 21) * 3, Height = h, Background = color };
                Canvas.SetLeft(part, j * 21); Canvas.SetTop(part, -h); cloud.Children.Add(part);
            }
            var x = 40 + i * 220;
            Canvas.SetLeft(cloud, x); Canvas.SetTop(cloud, 84 + i * 21);
            sky.Children.Add(cloud);
            if (move) cloud.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(x - 65, x + 80, TimeSpan.FromSeconds(27 + i * 5)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }
        if (wet)
        {
            // Two tiled bitmap layers keep the number of animation clocks constant.
            for (int k = 0; k < 2; k++)
            {
                var field = new Pixels(428, 216);
                for (int i = 0; i < (snow ? 110 : 180); i++)
                {
                    int x = rng.Next(428), y = rng.Next(216);
                    field.Rect(x, y, snow ? 1 + k : 1, snow ? 1 + k : rng.Next(3, 8), snow ? 0xf5fcffu : 0xbbdefdu);
                }
                var strip = new StackPanel { Opacity = snow ? .60 + k * .19 : .25 + k * .11 };
                var data = field.Image();
                for (int n = 0; n < 2; n++)
                {
                    var img = new Image { Source = data, Width = 1284, Height = 648 };
                    RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
                    strip.Children.Add(img);
                }
                sky.Children.Add(strip);
                if (move)
                {
                    var time = TimeSpan.FromSeconds((snow ? 10 : 1.55) / (k + 1));
                    strip.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-648, 0, time) { RepeatBehavior = RepeatBehavior.Forever });
                    strip.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(-12, -114, TimeSpan.FromSeconds(6 + k)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                }
            }
            if (move && cfg.Weather == "Гроза")
            {
                var flash = new Border { Width = 1152, Height = 648, Background = C("B6D7FF"), Opacity = 0 };
                sky.Children.Add(flash);
                var light = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(15), RepeatBehavior = RepeatBehavior.Forever };
                foreach (var (t, value) in new[] { (5d, 0d), (5.25, .25), (6.1, 0d) })
                    light.KeyFrames.Add(new LinearDoubleKeyFrame(value, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t))));
                flash.BeginAnimation(OpacityProperty, light);
            }
        }
    }
}
