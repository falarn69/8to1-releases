using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Media;
using System.Buffers.Binary;
using System.Diagnostics;


namespace LauncherLab;

public record Pack(string Name, string Version, string Folder, string Args, bool Fabric = false, string Id = "", string ModLoader = "", string LoaderVersion = "")
{
    public bool Standalone {get;init;}
    public string? ModrinthProject {get;init;}
    public string? ArchiveDigest { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string Kind => ModLoader is "vanilla" or "fabric" or "forge" or "neoforge"
        ? ModLoader : Fabric ? "fabric" : "vanilla";
}
public class Pref
{
    public FoxSave Fox {get;set;}=new();
    public List<SkinEntry> Wardrobe { get; set; } = [];
    public HashSet<string> SkinStars { get; set; } = [];
    public byte[]? Skin { get; set; }
    public bool Slim { get; set; }
    public bool Outer { get; set; } = true;
    public Dictionary<string, string> Covers { get; set; } = new();
    public Dictionary<string, string> Icons { get; set; } = new();
    public Dictionary<string,Dictionary<string,string>> PlannedMods {get;set;}=new();
    public List<DownloadRecord> Resume { get; set; } = new();
    public string Nickname { get; set; } = "";
    public List<string> SavedNicks {get;set;} = [];
    public bool FriendsUsed {get;set;}
    public string Season { get; set; } = "Авто";
    public Dictionary<string, List<string>> Projects { get; set; } = new();
    public bool Compact { get; set; }
    public string Sky { get; set; } = "";
    public string Weather { get; set; } = "Ясно";
    public Dictionary<string, JsonElement> Stars { get; set; } = new();
    public Dictionary<string, PlayStats> History { get; set; } = new();
    public bool SocialEnabled {get;set;}
    public int ChatKey {get;set;}
    public bool ChatAlerts {get;set;}=true;
    public string PlayerBio {get;set;}="";
    public string FavoriteInstance {get;set;}="";
    public int ProfileScene {get;set;}
    public Dictionary<string,long> TogetherSeconds {get;set;}=new();
    public string FriendStatus {get;set;}="";
    public bool ShareActivity {get;set;}
    public string SkyEffect {get;set;}="Нет";
    public bool MyClick {get;set;}
    public bool MyConfirm {get;set;}
    public string? ClickName {get;set;}
    public string? ConfirmName {get;set;}
    public bool Carved {get;set;}=true;
    public int Theme { get; set; } = 4;
    public bool Lite
    {
        get; set;
    }
    public bool Night
    {
        get; set;
    }
    public string Folder { get; set; } = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "8to1", "Library");
    public string Mode { get; set; } = "independent";
    public bool MatchVersion { get; set; } = true;
    public bool Remember
    {
        get; set;
    }
    public string Active { get; set; } = "";
    public string ClientId { get; set; } = "";
    public List<Pack> Archived { get; set; } = new();
    public List<Pack> Packs { get; set; } = new();
    public int Tone { get; set; } = 1;
    public int LastTone { get; set; } = 1;
    public double Volume { get; set; } = .36;
}
public partial class MainWindow : Window
{
    readonly string file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "8to1", "settings.json");
    readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(18) };
    readonly string[] themes = {
        "Светлая EAECE7 FFFDF5 233838 455E5D E3E9DA 7BD7BA",
        "Зелёная 10211E 18332C F4FFE9 BAD5BD 305345 B5E884",
        "Голубая DEECF8 F5FBFF 142D4B 385671 C8E0F5 72CCFF",
        "Коричневая 24191F 39252B FFF0D7 E6C5B3 603A36 FFC578",
        "Тёмная 0F1424 192238 F5F7FF C3CEE6 303F60 FFAC63" };
    readonly string[] names = { "Главная", "Версии", "Моды", "Мои сборки", "Настройки" };
    readonly string[] soundKeys = { "", "wood", "drop", "arcade", "harp" };
    readonly string[] soundNames = { "Тишина", "Дерево", "Капля", "Аркада", "Арфа" };
    readonly FontFamily display = new(new Uri("pack://application:,,,/"), "./Assets/Type/#EightBit");
    readonly Dictionary<string, byte[]> clips = new();
    readonly bool inspect = Environment.GetCommandLineArgs().Contains("--inspect");
    SoundPlayer? player;
    Pref cfg = new();
    int current;
    int generation;
    Brush bg = null!, panel = null!, ink = null!, muted = null!, surface = null!, accent = null!;
    static Brush C(string c)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString("#" + c)!;
        b.Freeze();
        return b;
    }
    void Palette()
    {
        var t = themes[cfg.Theme].Split();
        bg = C(t[1]);
        panel = C(t[2]);
        ink = C(t[3]);
        muted = C(t[4]);
        surface = C(t[5]);
        accent = C(t[6]);
        Resources["CarvedPanels"]=cfg.Carved;
        Resources["RailHover"]=Light?C("23678599"):C("1EFFFFFF");
        Root.Background = bg;
        Resources["Highlight"] = accent;
        Resources["KeyLine"] = edge;
        Resources["Paper"] = panel;
        Resources["Letter"] = ink;
        Foreground = ink;
    }
    void Save() => TrySave();
    bool TrySave()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(cfg));
                File.Move(temp, file, true); return true;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        catch (Exception e) { MessageBox.Show("Не удалось сохранить настройки.\n" + e.Message); return false; }
    }
    void Quiet()
    {
        player?.Stop();
        player?.Dispose();
        player = null;
    }
    byte[] Wave(bool confirm)
    {

        if(confirm?cfg.MyConfirm:cfg.MyClick){
            string custom=confirm?"my-confirm":"my-click";
            try{
                if(!clips.TryGetValue(custom,out var data))clips[custom]=data=ReadClick(ClickFile(confirm));
                return VolumeWave(data);
            }catch(Exception e)when(e is IOException or InvalidDataException or UnauthorizedAccessException){
                if(confirm)cfg.MyConfirm=false;else cfg.MyClick=false;
            }
        }
        string key = soundKeys[cfg.Tone] + (confirm ? "-confirm" : "-nav");
        if (!clips.TryGetValue(key, out var clip))
        {
            using var stream = Application.GetResourceStream(new Uri("Assets/Sound/" + key + ".wav", UriKind.Relative)).Stream;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            clips[key] = clip = buffer.ToArray();
        }
        return VolumeWave(clip);
    }
    byte[] VolumeWave(byte[] clip){
        byte[] wav = (byte[])clip.Clone();
        for (int i = 44; i < wav.Length; i += 2)
        {
            var word = wav.AsSpan(i, 2);
            BinaryPrimitives.WriteInt16LittleEndian(word, (short)(BinaryPrimitives.ReadInt16LittleEndian(word) * cfg.Volume));
        }
        return wav;
    }
    void Sound(bool confirm = false)
    {
        Quiet();
        if (cfg.Tone == 0 || cfg.Volume <= 0 || inspect)
            return;
        try
        {
            byte[] wav = Wave(confirm);
            player = new SoundPlayer(new MemoryStream(wav));
            player.Load();
            player.Play();
        }
        catch (InvalidOperationException) { Quiet(); }
    }
    public MainWindow()
    {
        InitializeComponent();
        var args = Environment.GetCommandLineArgs();
#if INSPECT
        if(inspect)file=System.IO.Path.Combine(AppContext.BaseDirectory,"qa-settings.json");
#else
        inspect = false;
#endif
        var available=SystemParameters.WorkArea;
        double factor=Math.Min(1,Math.Min(available.Width/1152d,available.Height/648d));
        if(factor>0 && factor<1){Width=1152*factor;Height=648*factor;}
        if (args.Contains("--preview") && SystemParameters.VirtualScreenTop <= -728 && SystemParameters.VirtualScreenWidth >= 1752)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = 600;
            Top = -728;
        }
        try
        {
            cfg = JsonSerializer.Deserialize<Pref>(File.ReadAllText(file)) ?? new();
        }
        catch { }
        if (cfg.Mode != "independent") { cfg.Mode = "independent"; cfg.Remember = false; }
        cfg.Theme = Math.Clamp(cfg.Theme, 0, 4);
        cfg.Volume = Math.Clamp(cfg.Volume, 0, 1);
        cfg.Tone = Math.Clamp(cfg.Tone, 0, 4);
        cfg.LastTone = Math.Clamp(cfg.LastTone, 1, 4);
        cfg.Archived ??= new();
        cfg.Packs ??= new();
        cfg.Projects ??= new();
        cfg.PlannedMods ??= new();
        cfg.Stars ??= new();
        cfg.History ??= new();
        if (string.IsNullOrEmpty(cfg.Sky)) cfg.Sky = cfg.Night ? "Ночь" : "Авто";
        cfg.Covers ??= new();
        cfg.Icons ??= new();
        cfg.Resume ??= new();
        cfg.SavedNicks??=[];
        cfg.Fox??=new();
        PreviewMouseMove+=(_,_)=>foxActive=Environment.TickCount64;
        PreviewKeyDown+=(_,_)=>foxActive=Environment.TickCount64;
        PrepareProfiles();
        InitSocial();
        Closed+=(_,_)=>{directLife?.Cancel();StopGameChat();};
        RestoreSkin();
        InstallCursor();
        var clock = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        clock.Tick += (_, _) =>
        {
            TrackTime();
            if (!running && current == 0 && popup == null && sceneKey != CurrentScene) Go(0);
        };
        clock.Start();
        Closing += OnClosing;
        Closed += (_, _) => { waitingClose = true; clock.Stop(); TrackTime(); };

        auth = new AccountService(cfg.ClientId);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("8to1-Launcher/0.16.1");
        Palette();
        Closed += (_, _) => { operation?.Cancel(); Quiet(); http.Dispose(); };
        PreviewKeyDown += HistoryKeys;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && popup != null) { if (operation != null) operation.Cancel(); else if (!firstMode) Dismiss(); e.Handled = true; } else if (e.Key == Key.Escape && current != 0) { if(past.Count>0)Step(false);else Go(0); e.Handled = true; } };
        Loaded += async (_, _) =>
        {
            Go(0);
            if (!cfg.Lite && !inspect)
            {
                var splash = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                splash.Children.Add(Logo(120));
                splash.Children.Add(Type("8to1", 48, Brushes.White));
                Intro.Children.Add(splash);
                splash.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
                await Task.Delay(530);
                Intro.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(210)));
                await Task.Delay(220);
            }
            Intro.Visibility = Visibility.Collapsed;
            if (!inspect && string.IsNullOrWhiteSpace(cfg.Nickname)) LocalProfile(true);

#if INSPECT
            if(inspect)await Examine();
#endif
        };
    }
    void MoveWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && e.ClickCount == 1)
            DragMove();
    }
    TextBlock Type(string text, double size, Brush? color = null) => new()
    {
        Text = text,
        FontSize = Math.Max(16, Math.Round(size / 8) * 8),
        FontFamily = display,
        Foreground = Light && ReferenceEquals(color,accent) ? (cfg.Theme==0?C("10604F"):C("15558C")) : color ?? ink,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    TextBlock Text(string text, double size = 16, Brush? color = null, bool bold = false) => Type(text, size, color);
    TextBlock FittedTitle(string title, double availableWidth)
    {
        var label = Type(title, 24);
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        if (label.DesiredSize.Width > availableWidth) label.FontSize = 16;
        label.ToolTip = title;
        return label;
    }
    static Image Logo(double size) => Sharp(Brand.Get(), size);
    static Image Sprite(string name, int size = 48) => Sharp(Sprites.Get(name), size);
    static StackPanel Line(params UIElement[] children)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var c in children)
            p.Children.Add(c);
        return p;
    }
    static T Gap<T>(T el, double left = 0, double top = 0, double right = 0, double bottom = 0) where T : FrameworkElement
    {
        el.Margin = new Thickness(left, top, right, bottom);
        return el;
    }
    Button ButtonFor(object content, Action click, string label, Brush? brush = null, bool audible = true)
    {
        var button = new Button { FontFamily = display, Content = content, Padding = new Thickness(0), Background = brush ?? Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Center };
        AutomationProperties.SetName(button, label);
        button.Click += (_, _) => { if (audible) Sound(); click(); };
        return button;
    }
    Button ActionButton(string name, Action act, bool main = false)
    {
        var b = ButtonFor(Text(name, 15, main ? C("181621") : ink, true), act, name, main ? accent : surface);
        b.Padding = new Thickness(18, 10, 18, 10);
        b.MinHeight = 43;
        return b;
    }
    void Go(int page)
    {
        if (operation != null)
            return;
        Dismiss();
        if(route.PageId!=page)
        {
            var next=new Route(page);
            if(page is 2 or 6)
            {
                var pack=ActivePack is {Standalone:false} a?a:null;
                next=new Route(page,pack?.Id??"",page==6 && cfg.Stars.Count!=0?cfg.Stars.Values.First().GetProperty("project_type").ToString():"mod"){MatchVersion=cfg.MatchVersion};
            }
            RecordRoute(next);
        }
        refreshCatalog=null;
        refreshJobs = null;
        current = page;
        generation++;
        Palette();
        Page.Children.Clear();
        Bar.Children.Clear();
        Chrome();
        switch (page)
        {
            case 0:
                Home();
                break;
            case 13: Friends();break;
            case 11: PackIntro();break;
            case 12:
            case 1:
                Versions();
                break;
            case 2:
                Mods();
                break;
            case 3:
                Packs();
                break;
            case 4:
                Settings();
                break;
            case 5: Downloads(); break;
            case 6: Mods(true); break;
            case 8: SkinPreview(); break;
            case 7:
                Statistics();
                break;
        }
        Transition(Page,7);
    }
}




