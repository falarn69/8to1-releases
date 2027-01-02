using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LauncherLab;

public sealed record FoxMemory(DateTime When, string Title, int Icon, int Coat, int Hat, int Wear,
    string? PackId=null, string? Picture=null, string? Visit=null);

public sealed partial class FoxSave
{
    // Floor anchors in units of two screen pixels, including the sleeping spot.
    byte[] floorPlan=[35,122,189,122,112,118];
    public byte[] FloorPlan
    {
        get=>floorPlan.ToArray();
        set { if(ValidPlan(value))floorPlan=value.ToArray(); }
    }
    internal static bool ValidPlan(byte[]? points)
    {
        if(points is not {Length:6})return false;
        for(int i=0;i<6;i+=2)
        {
            if(points[i] is <30 or >194 || points[i+1] is <108 or >136)return false;
            if(i==4 && points[i] is <38 or >186)return false;
            for(int j=0;j<i;j+=2)
                if(Math.Abs(points[i]-points[j])<(i==4?64:54))return false;
        }
        return true;
    }

    internal int AnchorX(int slot)=>floorPlan[2*slot]*2;
    internal int AnchorY(int slot)=>floorPlan[2*slot+1]*2;
    internal bool MoveAnchor(int slot,double x,double y)
    {
        var next=FloorPlan;
        int target=(int)Math.Clamp(Math.Round(x/2),slot==2?38:30,slot==2?186:194);
        for(int i=0;i<3;i++)
        {
            if(slot==i||Math.Abs(next[2*i]-target)>26)continue;
            next[2*i]=(byte)Math.Clamp((int)floorPlan[2*slot],38,186);
            next[2*i+1]=floorPlan[2*slot+1];
            target=Math.Clamp((int)floorPlan[2*i],38,186);
            break;
        }
        next[2*slot]=(byte)target;
        next[2*slot+1]=(byte)Math.Clamp(Math.Round(y/2),108,136);
        if(!ValidPlan(next))return false;
        floorPlan=next;
        return true;
    }

    public List<FoxMemory> Memories {get;set;}=[];
    string habits="";
    public string Habits
    {
        get=>habits;
        set
        {
            habits=new string((value??"").Where(c=>c is >= '1' and <= '3').TakeLast(12).ToArray());
            Nature=habits.Reverse().GroupBy(c=>c).OrderByDescending(g=>g.Count())
                .Select(g=>g.Key-'0').FirstOrDefault();
        }
    }
    public int GamesWon {get;set;}
    public bool? CaughtFirefly {get;set;}
    internal int Nature {get;private set;}
    internal void Learn(int habit)=>Habits+=habit;
    internal void Remember(string title,int icon,string? packId=null,string? picture=null,string? visit=null)
    {
        Memories??=[];
        Memories.Insert(0,new(DateTime.Now,title,icon,Coat,Hat,ExtraWear,packId,picture,visit));
        if(Memories.Count>48)Memories.RemoveRange(48,Memories.Count-48);
    }
}

public partial class MainWindow
{
    static readonly string[] NatureNames=["Любопытная","Ласковая","Игривая","Следопыт"];
    static readonly string[] NatureHints=[
        "Знакомится с тобой. Угощай её, играй и отправляй в походы.",
        "Дольше радуется поглаживанию и чаще виляет хвостом.",
        "Быстрее бежит за курсором и выше прыгает за огоньками.",
        "Чаще уходит изучать поляну и выглядывает из укрытия."];
    void RememberSession(long seconds)
    {
        var pack=cfg.Packs.FirstOrDefault(p=>p.Id==playingPack);
        if(pack==null||seconds<60)return;
        string? photo=null;
        try
        {
            var dir=Path.Combine(pack.Folder,"screenshots");
            if(Directory.Exists(dir))
            {
                PackArchive.PlainDirectory(dir);
                photo=new DirectoryInfo(dir).EnumerateFiles("*.png")
                    .Where(x=>x.LastWriteTimeUtc>=gameStartedUtc&&!x.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    .MaxBy(x=>x.LastWriteTimeUtc)?.Name;
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException){}
        cfg.Fox.Remember(pack.Name+"   /   "+PlayTime(seconds),11,pack.Id,photo);
    }

    BitmapSource? MemoryPhoto(FoxMemory entry)
    {
        if(entry.Picture is not {Length:>0} name||Path.GetFileName(name)!=name||
            !name.EndsWith(".png",StringComparison.OrdinalIgnoreCase)||name.Contains(':'))return null;
        var pack=cfg.Packs.FirstOrDefault(p=>p.Id==entry.PackId);
        if(pack==null)return null;
        try
        {
            ValidateFolder(pack);
            string dir=Path.Combine(pack.Folder,"screenshots");
            PackArchive.PlainDirectory(dir);
            var file=new FileInfo(Path.Combine(dir,name));
            if(!file.Exists||file.Length>24*1024*1024||file.Attributes.HasFlag(FileAttributes.ReparsePoint))return null;
            using var stream=file.OpenRead();
            return ChatImage(stream);
        }
        catch(Exception){return null;}
    }

    void FoxAlbum()
    {
        var f=cfg.Fox;
        f.Memories??=[];
        var d=Dialog("Альбом   /   "+f.Name,994);
        var page=new StackPanel{Width=448};
        var paper=new StackPanel{Width=450};
        d.Children.Add(Line(page,Gap(paper,24)));
        var list=List(paper,316);
        void ShowMemory(FoxMemory entry)
        {
            page.Children.Clear();
            if(entry.Visit is {} message&&ReadCard(message) is {} postcard)
            {
                var room=RoomView(postcard.Visitor(),false);
                page.Children.Add(new Viewbox{Height=208,Child=room});
            }
            else if(MemoryPhoto(entry) is {} picture)
                page.Children.Add(new Image{Source=picture,Width=448,Height=208,Stretch=Stretch.Uniform});
            else
            {
                var scene=new Canvas{Width=448,Height=208,ClipToBounds=true};
                var meadow=FireflyMeadow();
                Canvas.SetLeft(meadow,-68);
                scene.Children.Add(meadow);
                var pet=FoxScene(FoxPose(new FoxSave{Coat=entry.Coat,Hat=entry.Hat,ExtraWear=entry.Wear},look:1,wag:1));
                Canvas.SetTop(pet,48);Canvas.SetLeft(pet,76);scene.Children.Add(pet);
                var item=entry.Icon switch
                {
                    52 => PondSprite(2,80),
                    12 or (>=20 and <=25) or 27 => DigFind(entry.Icon,80),
                    _ => FoxFindArt(Math.Clamp(entry.Icon,0,FoxSave.TotalFinds-1),32)
                };
                var shadow = new Pixels(24,5);
                shadow.Contact(12,2,11,2);
                var contact=Sharp(shadow.Image(),48);
                contact.Height=10;
                Canvas.SetLeft(contact,270);
                Canvas.SetTop(contact,168);
                scene.Children.Add(contact);
                var source=(BitmapSource)item.Source;
                var rgba=new uint[source.PixelWidth*source.PixelHeight];
                source.CopyPixels(rgba,4*source.PixelWidth,0);
                int last=Array.FindLastIndex(rgba,c => (c >> 24) > 160);
                int baseline=last/source.PixelWidth+1;
                Canvas.SetTop(item,172-baseline*item.Height/source.PixelHeight);
                Canvas.SetLeft(item,294-item.Width/2);
                scene.Children.Add(item);
                page.Children.Add(scene);
            }
            page.Children.Add(Gap(Explain(entry.Title,ink),0,12));
            page.Children.Add(Gap(Explain(entry.When.ToString("dd.MM.yyyy   HH:mm")),0,6));
        }
        foreach(var entry in f.Memories.OfType<FoxMemory>().Take(48))
        {
            var label=Text(entry.Title,16,ink);
            label.Width=290;label.TextTrimming=TextTrimming.CharacterEllipsis;
            var thumb=entry.Icon==52?PondSprite(2,32):FoxFindArt(Math.Clamp(entry.Icon,0,FoxSave.TotalFinds-1),32);
            var button=ButtonFor(Line(thumb,Gap(label,10)),()=>ShowMemory(entry),entry.Title,surface);
            button.Height=50;button.Padding=new Thickness(10,0,0,0);
            button.HorizontalContentAlignment=HorizontalAlignment.Left;
            list.Children.Add(Gap(button,0,0,10,6));
        }
        if(f.Memories.OfType<FoxMemory>().FirstOrDefault() is {} first)ShowMemory(first);
        else
        {
            page.Children.Add(RoomView(f,false));
            list.Children.Add(Explain("Здесь появятся первые победы, подарки и походы. Сыграй с лисой или проведи в Minecraft хотя бы минуту."));
        }
        d.Children.Add(Gap(Explain("Последние 48 событий на этом ПК. Для игровой записи лиса показывает последний снимок F2 за сеанс, пока он есть в сборке."),0,12));
        d.Children.Add(Gap(Line(ActionButton("В домик",FoxHouse),Gap(ActionButton("Мини-игры",FoxGames,true),10)),0,14));
    }
}
