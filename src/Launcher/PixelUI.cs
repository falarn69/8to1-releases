using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;

namespace LauncherLab;

public partial class MainWindow
{
    // One module is two display pixels. The controls share the same 12 x 12 grid.
    static readonly Dictionary<string, string> Marks = new()
    {
        ["home"] = ".....##...../....####..../...######.../..###..###../.###....###./###......###/.##......##./.##.####.##./.##.####.##./.##.####.##./.##.####.##./.##########.",
        ["snow"] = "..#..##..#../...#.##.#.../#...####...#/##...##...##/..##.##.##../.##########./.##########./..##.##.##../##...##...##/#...####...#/...#.##.#.../..#..##..#..",
        ["rain"] = "....####..../...######.../..##....##../.##......##./##........##/############/............/..##..##..##/.##..##..##./............/..##..##..##/.##..##..##.",
        ["storm"] = "....####..../...######.../..##....##../.##......##./##........##/#####..#####/....###...../...###....../..######..../.....##...../....##....../...##.......",
        ["menu"] = "............/############/############/............/............/############/############/............/............/############/############",
        ["get"] = ".....##...../.....##...../.....##...../..##.##.##../..########../...######.../....####..../.....##...../............/##........##/############/############",
        ["stats"] = ".........###/.........###/.........###/.....###.###/.....###.###/.....###.###/.###.###.###/.###.###.###/.###.###.###/.###.###.###/............/############",
        ["clock"] = "...######.../..########../.##......##./##...##...##/##...##...##/##...####.##/##...####.##/##........##/##........##/.##......##./..########../...######...",
        ["cloud"] = "............/............/....####..../...######.../..##....##../.###....###./##........##/##........##/##........##/.##########./..########..",
        ["exit"] = "............ /.##......##. /.###....###. /..###..###.. /...######... /....####.... /....####.... /...######... /..###..###.. /.###....###. /.##......##. /............",
        ["min"] = "............ /............ /............ /............ /............ /............ /............ /............ /.##########. /.##########.",
        ["play"] = "..##......../..###......./..#####...../..######..../..########../..#########./..#########./..########../..######..../..#####...../..###......./..##........",
        ["cog"] = ".....##...../.##..##..##./.##########./..########../..##....##../####....####/####....####/..##....##../..########../.##########./.##..##..##./.....##.....",
        ["volume"] = "..........#./....##.....#/...###..#..#/..####...#.#/######...#.#/######...#.#/######...#.#/######...#.#/..####...#.#/...###..#..#/....##.....#/..........#.",
        ["quiet"] = "............/....##....../...###....../..####....../######.#...#/######..#.#./######...#../######..#.#./..####.#...#/...###....../....##......",
        ["right"] = "............/...##......./...###....../....###...../.....###..../......###.../......###.../.....###..../....###...../...###....../...##.......",
        ["back"] = "............/....##....../...###....../..###......./.###......../############/############/.###......../..###......./...###....../....##......",
        ["moon"] = "....###...../..####....../.####....../.###......../###........./###........./####.......#/.####.....##/.######..###/..#########./...#######../.....###....",
        ["sun"] = ".....##...../.#...##...#./..#......#../....####..../...######.../##.######.##/##.######.##/...######.../....####..../..#......#../.#...##...#./.....##.....",
        ["plus"] = "............/.....##...../.....##...../.....##...../.....##...../.##########./.##########./.....##...../.....##...../.....##...../.....##.....",
        ["link"] = ".....#######/.....#######/.........###/........####/.......##.##/......##..##/.....##...##/....##....../...##......./..##......../.##.........",
        ["check"] = "............/..........##/.........###/........###./.......###../......###.../##...###..../###.###...../.#####....../..###......./...#........",
        ["star"] = ".....##...../.....##...../....####..../....####..../############/.##########./..########../...######.../..########../..###..###../..##....##..",
        ["search"] = "..#####...../.#######..../##.....##.../##.....##.../##.....##.../##.....##.../##.....##.../.#######..../..#####.##../........###./.........###/..........##",
        ["folder"] = "............/.####......./######....../############/##........##/##.#########/##.#########/###########./###########./##########../##########..",
        ["heart"] = "............/.###....###./#####..#####/############/############/############/.##########./..########../...######.../....####..../.....##....."
    };
    static Image Mark(string name, Brush paint, int scale = 2)
    {
        var c = ((SolidColorBrush)paint).Color;
        uint rgb = (uint)(c.R << 16 | c.G << 8 | c.B);
        var p = new Pixels(12, 12);
        var rows = Marks[name].Split('/');
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#')
                    p.Rect(x, y, 1, 1, rgb);
        return Sharp(p.Image(), 12 * scale);
    }
    static Image Sharp(BitmapSource data, double size)
    {
        var img = new Image { Source = data, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
        return img;
    }
    bool Light => cfg.Theme is 0 or 2;
    Brush onAccent => C("101C2C");
    Brush edge => Light ? C("8599AE") : C("090E19");
    Brush brandColor => Light ? C("18476D") : accent;
    Button ControlKey(string icon, string title, Action act, bool audible = true)
    {
        var fg = ink;
        var back = surface;
        var b = ButtonFor(Mark(icon, fg), act, title, back, audible);
        b.Width = b.Height = 44;
        b.ToolTip = title;
        if (icon == "exit")
        {
            b.MouseEnter += (_, _) => { b.Background = C("CD414A"); b.Content = Mark(icon, Brushes.White); };
            b.MouseLeave += (_, _) => { b.Background = back; b.Content = Mark(icon, fg); };
        }
        return b;
    }
    void Chrome()
    {
        Bar.Children.Clear();
        var fg = ink;
        var label = current == 0 && cfg.Compact ? Line(Logo(48)) : Line(Logo(48), Gap(Type("8to1", 32, current == 0 && Light ? ink : fg), 12));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        Bar.Children.Add(Gap(label, current == 0 ? (cfg.Compact ? 20 : 26) : 34));
        NavigationButtons();
        Indicator();
        var buttons = Line();
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.VerticalAlignment = VerticalAlignment.Center;
        Bar.Children.Add(Gap(buttons, 0, 0, 30));
        if (current == 0)
        {
            var skin = ButtonFor(Gap(Type("Скины", 16, ink), 13, 0, 13, 0), () => Go(8), "Скины", surface);
            skin.Height = 44;skin.MinWidth=98;
            buttons.Children.Add(Gap(skin, 0, 0, 8));
        }
        if (current == 0)
        {
            var sky = ButtonFor(Line(Mark(cfg.Weather switch{"Снег"=>"snow","Дождь"=>"rain","Гроза"=>"storm",_=>Phase=="Ночь"?"moon":"sun"}, ink),
                Gap(Text(cfg.Weather, 16, ink), 10)), WorldOptions, "Пейзаж", surface);
            sky.Height = 44;sky.MinWidth=128;
            sky.Padding = new Thickness(16, 0, 16, 0);
            sky.ToolTip = "Время суток и погода";
            buttons.Children.Add(Gap(sky, 0, 0, 8));
        }
        if (current != 5 && (Busy || current != 0))
            buttons.Children.Add(Gap(ControlKey("get", "Загрузки", () => Go(5)), 0, 0, 8));
        bool silent = cfg.Tone == 0 || cfg.Volume == 0;
        buttons.Children.Add(ControlKey(silent ? "quiet" : "volume", silent ? "Включить звук" : "Выключить звук", () =>
        {
            if (silent)
            {
                cfg.Tone = cfg.LastTone;
                if (cfg.Volume == 0)
                    cfg.Volume = .35;
                Sound(true);
            }
            else
            {
                cfg.LastTone = cfg.Tone;
                cfg.Tone = 0;
                Quiet();
            }
            Save();
            if (current == 4)
                Go(4);
            else
                Chrome();
        }, false));
        if (current != 4)
            buttons.Children.Add(Gap(ControlKey("cog", "Настройки", () => Go(4)), 8));
        buttons.Children.Add(Gap(new Border { Background = fg, Opacity = .38, Width = 2, Height = 24 }, 18, 0, 18));
        buttons.Children.Add(ControlKey("min", "Свернуть", () => WindowState = WindowState.Minimized, false));
        buttons.Children.Add(Gap(ControlKey("exit", "Закрыть", Close, false), 8));
    }
}


