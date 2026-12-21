using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;

namespace LauncherLab;

public partial class MainWindow
{
    sealed record BoostMod(string Name,string Project,string Match);
    static int ProfileChunks(int ram,int threads,string gpu)
    {
        if(ram<=6||threads<=4)return 6;
        bool discrete=Regex.IsMatch(gpu,@"GeForce (RTX|GTX)|Radeon (RX|Pro)|Arc [AB]\d",RegexOptions.IgnoreCase);
        if(!discrete||ram<12||threads<8||Regex.IsMatch(gpu,@"GTX (1630|1050|950|750)\b|RX (550|560|6400)\b",RegexOptions.IgnoreCase))return 8;
        return ram>=24&&threads>=12&&Regex.IsMatch(gpu,@"RTX [345]\d{3}|RX [67]\d{3}",RegexOptions.IgnoreCase)?16:12;
    }
    static IEnumerable<BoostMod> Suggestions(Pack p)
    {
        if(p.Standalone||p.Kind=="vanilla"||GameEngine.IsHistorical(p.Version))yield break;
        if(p.Kind=="forge")
            yield return new("Embeddium","sk9rgfiA","embeddium");
        else
        {
            yield return new("Sodium","AANobbMI","sodium");
            yield return new("Lithium","gvQqBUqZ","lithium");
        }
        yield return new("FerriteCore","uXXizFIs","ferritecore");
        yield return new("Entity Culling","NNAgCjsB","entityculling");
        if(p.Kind=="forge" && Version.TryParse(p.Version,out var mc) && mc<new Version(1,13))
            yield return new("FoamFix","jupr7Bf5","foamfix");
    }
    static string? BlockReason(BoostMod mod,string[] files)
    {
        if(files.Any(s=>Regex.IsMatch(s,"^"+mod.Match+@"([0-9._+-]|$)",RegexOptions.IgnoreCase)))
            return "Уже в папке модов";
        if(files.Any(s=>Regex.IsMatch(s,@"^(optifine|optifabric|rubidium|embeddium|sodium)([0-9._+-]|$)",RegexOptions.IgnoreCase)) &&
           mod.Name is "Sodium" or "Embeddium")return "Другой рендерер";
        if(mod.Name=="FoamFix"&&files.Any(s=>s.StartsWith("vintagefix",StringComparison.OrdinalIgnoreCase)))return "Уже есть VintageFix";
        return null;
    }
    static string[] LocalJars(Pack p)
    {
        ValidateFolder(p);
        var dir=Path.Combine(p.Folder,"mods");
        if(!Directory.Exists(dir))return [];
        PackArchive.PlainDirectory(dir);
        return Directory.EnumerateFiles(dir).Where(x=>x.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)||x.EndsWith(".jar.disabled",StringComparison.OrdinalIgnoreCase)).Select(x=>Path.GetFileName(x)).ToArray();
    }
    async void Performance(Pack p)
    {
        if(running||Busy){Notice("Сборка занята","Закрой игру и дождись завершения загрузок.");return;}
        string[] jars;
        try{jars=LocalJars(p);}catch(Exception ex){Notice("Не удалось проверить сборку",SafeMessage(ex));return;}
        string gpu=GraphicsName();
        int ram=RamGB,cores=Environment.ProcessorCount;
        int suggested=ProfileChunks(ram,cores,gpu),chunks=suggested;
        int memory=SuggestedMemory;
        bool graphics=GraphicsSupported(p),useMemory=false;
        var options=Suggestions(p).ToArray();
        var chosen=new Dictionary<BoostMod,ModInstaller.ModChoice>();
        var d=Dialog("Оптимизация  /  "+p.Name,920);
        var modal=popup;
        var processor=ProcessorName().Split('@')[0].Replace("(R)","").Replace("(TM)","").Replace(" CPU","").Trim();
        var cpu=Text($"{Loader(p)}  {p.Version}    /    {ram} ГБ ОЗУ    /    {cores} потоков    /    "+processor,16,muted);
        cpu.ToolTip=cpu.Text;d.Children.Add(cpu);
        var video=Text(gpu,16,muted);video.ToolTip=gpu;d.Children.Add(Gap(video,0,5));
        var heading=Line(Type("Моды",20),Gap(Text("Проверяем выпуски на Modrinth…",16,muted),18));
        var status=(TextBlock)heading.Children[1];d.Children.Add(Gap(heading,0,16,0,10));
        var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        d.Children.Add(tiles);
        var settings=new StackPanel();
        d.Children.Add(Gap(Box(settings,14),0,12));
        var previous=new Dictionary<string,int>();
        try
        {
            var path=Path.Combine(p.Folder,"options.txt");
            if(File.Exists(path))
            {
                NoLink(path);
                if(new FileInfo(path).Length<=4*1024*1024)
                    foreach(var line in File.ReadLines(path))
                    {
                        var parts=line.Split(':',2);
                        if(parts.Length==2 && (parts[0]=="renderDistance"||parts[0]=="simulationDistance")&&int.TryParse(parts[1],out var n)&&n is >0 and <=1024)
                            previous[parts[0]]=n;
                    }
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        string Compare(string key,int n)=>previous.TryGetValue(key,out var old)&&old!=n?old+" > "+n:n.ToString();
        var presets=Line();settings.Children.Add(presets);
        var preview=Text("",16,ink);settings.Children.Add(Gap(preview,0,10));
        var java=Line();settings.Children.Add(Gap(java,0,10));
        void Draw()
        {
            presets.Children.Clear();java.Children.Clear();
            if(graphics)
            {
                presets.Children.Add(Gap(Text("Графика",16,muted),0,0,14));
                foreach(var (label,value) in new[]{("Больше FPS",6),("По железу",suggested),("Дальше видно",16)})
                {
                    var b=ActionButton(label,()=>{chunks=value;Draw();},chunks==value && (label=="По железу"||value!=suggested));
                    presets.Children.Add(Gap(b,0,0,8));
                }
                preview.Text=$"Дальность  {Compare("renderDistance",chunks)} чанков"+(Modern(p)?$"    /    Симуляция  {Compare("simulationDistance",Math.Max(5,chunks/2))}":"")+"    /    Тени сущностей  "+(chunks>=12?"вкл":"выкл");
            }
            else preview.Text="Для этой версии автоматические настройки графики недоступны.";
            java.Children.Add(ActionButton(useMemory?"Память Java  /  "+memory+" ГБ":"Память Java  /  не менять",()=>{useMemory=!useMemory;Draw();Actions();},useMemory));
            java.Children.Add(Gap(Text("Рекомендация  "+memory+" ГБ",16,muted),14));
        }
        var ask=Text(graphics?"Изменить настройки графики?":"Выбери действие",16,ink);
        d.Children.Add(Gap(ask,0,14,0,9));
        var buttons=Line();d.Children.Add(buttons);
        var bottom=Line(ActionButton("Закрыть",Dismiss));
        if(File.Exists(UndoPath(p)))bottom.Children.Add(Gap(ActionButton("Откат настроек",()=>RestoreTuning(p)),10));
        d.Children.Add(Gap(bottom,0,12));
        bool ready=false;
        void Actions()
        {
            buttons.Children.Clear();
            if(!ready){buttons.Children.Add(Text("Подбираем моды под версию и загрузчик…",16,muted));return;}
            status.Text=options.Length==0?"Для модов нужна сборка Fabric, Forge или NeoForge.":$"Выбрано  {chosen.Count}   /   Моды выполняют код при запуске игры.";
            void Start(bool change)
            {
                if(modal!=popup)return;
                RunBoost(p,chosen.ToArray(),change?chunks:0,useMemory?memory:0);
            }
            if(chosen.Count>0||useMemory)buttons.Children.Add(Gap(ActionButton(useMemory?(chosen.Count>0?"Моды и память":"Только память"):"Только моды",()=>Start(false),true),0,0,10));
            if(graphics)buttons.Children.Add(ActionButton(chosen.Count>0?"Моды и графика":"Применить графику",()=>Start(true),chosen.Count==0));
            if(buttons.Children.Count==0)buttons.Children.Add(Explain("Включи подбор памяти Java, чтобы применить его."));
            if(graphics && !useMemory && chosen.Count==0)buttons.Children.Add(Gap(ActionButton("Оставить как есть",Dismiss),10));
        }
        Draw();Actions();
        if(options.Length>0)
        {
            using var cancel=new CancellationTokenSource();
            void Stop(object sender,RoutedEventArgs e)=>cancel.Cancel();
            d.Unloaded+=Stop;
            async Task<(ModInstaller.ModChoice? release,string reason)> Check(BoostMod m)
            {
                if(BlockReason(m,jars) is {} block)return (null,block);
                try
                {
                    var releases=await ModInstaller.Choices(m.Project,p.Version,p.Kind,cancel.Token);
                    var stable=releases.FirstOrDefault(x=>x.Channel=="release");
                    return (stable,stable==null?"Нет релиза":"");
                }
                catch(Exception){return (null,"Нет ответа");}
            }
            var matches=await Task.WhenAll(options.Select(Check));
            d.Unloaded-=Stop;
            if(popup!=modal)return;
            for(int i=0;i<options.Length;i++)
            {
                var m=options[i];var (release,reason)=matches[i];
                var b=ActionButton(m.Name,()=>{});
                b.Height=42;
                void Paint()
                {
                    bool yes=chosen.ContainsKey(m);
                    var color=yes?Good:muted;
                    b.Content=Line(Mark(yes?"check":"plus",color,1),Gap(Text(m.Name,16,ink),10),
                        Gap(Text(release==null?reason:yes?"Выбран":"Добавить",16,color),12));
                    b.ToolTip=release?.Filename??reason;
                }
                if(release!=null)
                {
                    chosen[m]=release;
                    b.Click+=(_,_)=>{if(!chosen.Remove(m))chosen[m]=release;Paint();Actions();};
                }
                else b.IsEnabled=false;
                Paint();tiles.Children.Add(Gap(b,0,0,6,5));
            }
        }
        ready=true;Actions();
    }
    void RestoreTuning(Pack p)
    {
        if(Busy||running)return;
        try
        {
            var index=cfg.Packs.IndexOf(p);
            if(index<0)return;
            var restored=Adjust(p,0,0,true);
            cfg.Packs[index]=restored;Save();Manage(restored);
            Notify("Настройки восстановлены","Моды не изменены. Отключить их можно в разделе «Моды».");
        }
        catch(Exception ex){Notice("Не удалось вернуть настройки",SafeMessage(ex));}
    }
    void RunBoost(Pack p,KeyValuePair<BoostMod,ModInstaller.ModChoice>[] mods,int chunks,int memory)
    {
        if(Busy||running||!cfg.Packs.Contains(p)){Notice("Сборка занята","Открой сборку после завершения загрузок.");return;}
        Work("Оптимизация  /  "+p.Name,async(progress,ct)=>{
            var index=cfg.Packs.IndexOf(p);
            if(index<0)throw new IOException("Сборка изменилась.");
            ValidateFolder(p);
            var errors=new List<string>();var done=new List<string>();
            foreach(var (mod,release) in mods)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if(BlockReason(mod,LocalJars(p)) is {} why){errors.Add(mod.Name+" — "+why);continue;}
                    var tracked=new List<string>();
                    await ModInstaller.InstallAsync(mod.Project,"mod",p.Version,p.Kind,p.Folder,new TransferProgress(progress),ct,tracked,release.Id);
                    cfg.Projects[p.Id]=cfg.Projects.GetValueOrDefault(p.Id,[]).Concat(tracked).Distinct().ToList();
                    if(cfg.PlannedMods.TryGetValue(p.Id,out var planned))foreach(var id in tracked)planned.Remove(id);
                    done.Add(mod.Name);Save();
                }
                catch(Exception ex) when(!ct.IsCancellationRequested && ex is not OutOfMemoryException){errors.Add(mod.Name+" — "+SafeMessage(ex));}
            }
            ct.ThrowIfCancellationRequested();
            if(chunks>0||memory>0)
            {
                index=cfg.Packs.IndexOf(p);
                if(index<0)throw new IOException("Сборка изменилась.");
                cfg.Packs[index]=Adjust(p,chunks,memory,false,memory>0);
                Save();
            }
            var result=(done.Count==0?"":"Моды  /  "+string.Join(", ",done)+"\n")+
                (chunks>0?"Дальность  "+chunks+" чанков":"Графика не менялась")+
                (memory>0?"   /   Java  "+memory+" ГБ":"");
            if(errors.Count>0)throw new ModQueueError(result+"\n"+string.Join("\n",errors),done.Count+(chunks>0||memory>0?1:0));
            return result;
        });
    }
}
