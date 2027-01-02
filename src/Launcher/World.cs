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
    string Phase => cfg.Sky == "Авто" ? DateTime.Now.Hour switch { < 6 or >= 22 => "Ночь", < 9 => "Рассвет", >= 17 => "Закат", _ => "День" } : cfg.Sky;
    string Season => cfg.Season == "Авто" ? DateTime.Now.Month switch { 12 or <= 2 => "Зима", <= 5 => "Весна", <= 8 => "Лето", _ => "Осень" } : cfg.Season;
    string CurrentScene => Phase + cfg.Weather + Season + running;
    void SkyDecor(){
        if(cfg.SkyEffect=="Нет")return;
        if(cfg.SkyEffect is "Сияние" or "Оба"){
            var p=new Pixels(384,64);
            for(int x=0;x<384;x++){
                int edge=32+(int)(7*Math.Sin(x*.07)+6*Math.Sin(x*.033));
                int height=19+(int)(6*Math.Cos(x*.19)+3*Math.Sin(x*.74));
                uint tint=Pixels.Mix(0x54fcd3,0xb699ff,.5+.5*Math.Sin(x*.039));
                for(int y=-4;y<height;y++){
                    double strength=y<0?1+y/4.0:Math.Pow(1-y/(double)height,1.8);
                    p.TintPixel(x,edge-y,tint,strength*(.74+.23*Math.Sin(x*.79)));
                }
            }
            var lights=Sharp(p.Image(),1152);lights.Height=192;lights.IsHitTestVisible=false;lights.Opacity=.52;
            lights.OpacityMask=new LinearGradientBrush(Colors.Transparent,Colors.White,90){GradientStops={new GradientStop(Colors.Transparent,.18),new GradientStop(Colors.White,.65)}};
            Place(lights,0,0);
            if(AnimateWorld)lights.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,.55,TimeSpan.FromSeconds(4)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
        }
        if(cfg.SkyEffect is "Звездопад" or "Оба"){
            for(int j=0;j<3;j++){
                var p=new Pixels(42,19);
                for(int i=0;i<38;i++)p.TintPixel(i+2,16-i*2/5,0xfff4ce,1-i/38d);
                p.Rect(0,16,6,1,0xffeed6);p.Rect(2,14,1,5,0xffeed6);
                var star=Sharp(p.Image(),84);star.IsHitTestVisible=false;
                Place(star,522+j*204,32+(j*43)%96);
                if(!AnimateWorld)continue;
                var travel=new TranslateTransform();star.RenderTransform=travel;
                var span=TimeSpan.FromSeconds(7+2*j);
                var drift=new DoubleAnimationUsingKeyFrames{Duration=span,RepeatBehavior=RepeatBehavior.Forever};
                drift.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));drift.KeyFrames.Add(new LinearDoubleKeyFrame(-195,TimeSpan.FromSeconds(.95)));
                var fade=new DoubleAnimationUsingKeyFrames{Duration=span,RepeatBehavior=RepeatBehavior.Forever};
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));fade.KeyFrames.Add(new LinearDoubleKeyFrame(.95,TimeSpan.FromSeconds(.26)));fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.FromSeconds(.95)));
                var fall=new DoubleAnimationUsingKeyFrames{Duration=span,RepeatBehavior=RepeatBehavior.Forever};
                fall.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));fall.KeyFrames.Add(new LinearDoubleKeyFrame(78,TimeSpan.FromSeconds(.95)));
                drift.BeginTime=fall.BeginTime=fade.BeginTime=TimeSpan.FromSeconds(j*2);
                star.Opacity=0;star.BeginAnimation(OpacityProperty,fade);
                travel.BeginAnimation(TranslateTransform.XProperty,drift);travel.BeginAnimation(TranslateTransform.YProperty,fall);
            }
        }
    }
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
        Picker("Время суток  /  Авто по часам компьютера", ["Авто", "Рассвет", "День", "Закат", "Ночь"], cfg.Sky, v => cfg.Sky = v);
        Picker("Погода в меню", ["Ясно", "Дождь", "Снег", "Гроза"], cfg.Weather, v => cfg.Weather = v);
        Picker("Эффекты неба", ["Нет","Сияние","Звездопад","Оба"], cfg.SkyEffect, v => cfg.SkyEffect = v);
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
