using System.IO;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static bool Retro(Pack p)=>Version.TryParse(p.Version,out var version)&&version<new Version(1,17);
    static string TunnelProject(Pack p)=>Retro(p)?"L6TtRc14":"qANg5Jrr";
    static string TunnelName(Pack p)=>Retro(p)?"e4mc Retro":"e4mc";

    static async Task<ModInstaller.ModChoice?> TunnelRelease(Pack p,CancellationToken ct){
        var releases=await ModInstaller.Choices(TunnelProject(p),p.Version,p.Kind,ct);
        var stable=releases.Where(r=>r.Channel=="release").ToArray();
        if(stable.Length==0)return null;
        if(stable[0].RequiredProjects.Contains("ghjoiQAl")&&
            (await ModInstaller.Choices("ghjoiQAl",p.Version,p.Kind,ct)).Length==0)
            return stable.FirstOrDefault(r=>!r.RequiredProjects.Contains("ghjoiQAl"))??
                throw new InvalidDataException("Для "+p.Version+" нет совместимого UniMixins, который требует e4mc Retro. Можно отправить адрес готового сервера.");
        return stable[0];
    }
    static string? TunnelFile(Pack pack)
    {
        var dir=System.IO.Path.Combine(pack.Folder,"mods");
        if(!Directory.Exists(dir))return null;
        return Directory.EnumerateFiles(dir,"*.jar*")
            .Select(System.IO.Path.GetFileName)
            .FirstOrDefault(n=>n!=null&&n.StartsWith("e4mc",StringComparison.OrdinalIgnoreCase)
                &&(n.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)||n.EndsWith(".jar.disabled",StringComparison.OrdinalIgnoreCase)));
    }

    async void InternetWorld(Pack pack)
    {
        if(SteamPack(pack)){SteamHost(pack);return;}
        var body=Dialog("Мир через интернет",764);
        var owner=popup;
        body.Children.Add(Text(pack.Version+"   /   "+Loader(pack)+"   /   "+TunnelName(pack),16,accent));
        body.Children.Add(Gap(Explain("1. Установи e4mc на компьютере хозяина и запусти сборку.\n2. В одиночном мире нажми Esc → Открыть для сети.\n3. Скопируй домен из игрового чата. В 8to1 открой «Друзья», выбери друга и нажми «Игра».",ink),0,16));
        body.Children.Add(Gap(Explain("С модом каждое открытие для сети может сделать мир доступным через интернет. Адрес публичный. Передавай его только знакомым. Чтобы закрыть доступ, выйди из мира. Для обычной локальной игры отключи мод до запуска."),0,16));
        body.Children.Add(Gap(Explain("Другу нужен совместимый клиент. Вход по локальному нику может не пройти проверку сессии Minecraft."),0,12));
        var state=Explain("Проверяем совместимость…",accent);
        body.Children.Add(Gap(state,0,16));
        var row=Line(ActionButton("О моде",()=>Open("https://modrinth.com/mod/"+TunnelProject(pack))),Gap(ActionButton("Закрыть",Dismiss),8));
        body.Children.Add(Gap(row,0,18));
        try{
            if(pack.Kind=="vanilla"||GameEngine.IsHistorical(pack.Version)){
                state.Text="Нужна совместимая сборка Fabric, Forge или NeoForge. Существующий мир автоматически не переносится.";return;
            }
            ValidateFolder(pack);
            var file=TunnelFile(pack);
            if(file!=null){
                state.Text=file.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase)?"e4mc отключён. Включи его в списке модов.":"Найден "+file+". После установки мода перезапусти игру.";
                return;
            }
            if(running||Busy){state.Text="Перед установкой закрой игру и дождись завершения загрузок.";return;}
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var release=await TunnelRelease(pack,timeout.Token);
            if(owner!=popup)return;

            if(release==null){state.Text="Для этой версии и загрузчика нет стабильного выпуска e4mc.";return;}
            state.Text=release.Filename+"   /   Modrinth";
            row.Children.Insert(0,Gap(ActionButton("Установить "+TunnelName(pack),()=>{
                Work("Мир через интернет   /   e4mc",async (progress,ct)=>{
                    await InstallTunnel(pack,release.Id,progress,ct);
                    return "e4mc установлен. Зайди в мир и нажми «Открыть для сети».";
                });
            },true),0,0,8));
        }catch(InvalidDataException e){state.Text=e.Message;}catch(Exception e){state.Text="Не удалось проверить e4mc. "+SafeMessage(e);}
    }
}