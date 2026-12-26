using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows.Controls;

namespace LauncherLab;

internal static class LanSupport
{
    const string Hash="15577C28814CDA5CE0D6C0E9039A093A6227E2C9EC3716DAE9C840EC0A99E263";
    const string Filename="lanserverproperties-1.0.jar";
    static readonly HttpClient Client=new(new HttpClientHandler{AllowAutoRedirect=true,MaxAutomaticRedirections=4}){Timeout=TimeSpan.FromSeconds(25)};
    static bool Valid(string f){
        var info=new FileInfo(f);
        return info.Length==7742&&!info.Attributes.HasFlag(FileAttributes.ReparsePoint)&&Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)))==Hash;
    }
    internal static bool Check(string folder){
        var dir=Path.Combine(folder,"mods");
        if(!Directory.Exists(dir))return false;
        if(File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))throw new IOException("Проверь папку mods. Ссылки не поддерживаются.");
        bool present=false;
        foreach(var file in Directory.EnumerateFiles(dir)){
            string n=Path.GetFileName(file).ToLowerInvariant();
            if(n.EndsWith(".jar")&&(n.StartsWith("e4mc")||n.StartsWith("multiplayer-")))
                throw new IOException("В модах сборки отключи e4mc и Steam P2P. Затем повтори запуск.");
            if(n.StartsWith("lanserverproperties")&&n.EndsWith(".jar.disabled"))
                throw new IOException("Включи LAN Server Properties в модах сборки.");
            if(!n.EndsWith(".jar"))continue;
            if(Valid(file)){
                if(present)throw new IOException("В сборке две копии LAN Server Properties. Оставь одну.");
                present=true;
            }else if(n.StartsWith("lanserverproperties"))throw new IOException("Установлен другой LAN Server Properties. Проверь версию в модах сборки.");
        }
        return present;
    }
    internal static async Task Install(string folder,CancellationToken ct){
        if(Check(folder))return;
        var dir=Directory.CreateDirectory(Path.Combine(folder,"mods")).FullName;
        var tmp=Path.Combine(dir,".lan-"+Guid.NewGuid().ToString("N")+".tmp");
        try{
            using var response=await Client.GetAsync("https://edge.forgecdn.net/files/2994/188/"+Filename,HttpCompletionOption.ResponseHeadersRead,ct);
            response.EnsureSuccessStatusCode();
            await response.Content.LoadIntoBufferAsync(7742,ct);
            await File.WriteAllBytesAsync(tmp,await response.Content.ReadAsByteArrayAsync(ct),ct);
            if(!Valid(tmp))throw new IOException("Мод не прошёл проверку. Файл не установлен.");
            ct.ThrowIfCancellationRequested();
            if(!Check(folder))File.Move(tmp,Path.Combine(dir,Filename));
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}

public partial class MainWindow
{
    void Together(Pack pack){
        var d=Dialog("Играть с другом",790);
        d.Children.Add(Text(pack.Name+"   /   "+pack.Version+"   /   "+Loader(pack),16,accent));
        d.Children.Add(Gap(Explain("Создаёшь мир? Выбери способ связи. Если тебя пригласили, открой чат друга и прими приглашение."),0,12));
        var modes=Line(ActionButton("Напрямую",()=>DirectSetup(pack),true));
        if(HasSteam(pack))modes.Children.Add(Gap(ActionButton("Через Steam",()=>SteamHost(pack)),8));
        if(!running)modes.Children.Add(Gap(ActionButton("Выбор сборки",PickWorldPack),8));
        modes.Children.Add(Gap(ActionButton("Другие способы",()=>InternetWorld(pack)),8));
        d.Children.Add(Gap(modes,0,14));
        d.Children.Add(Gap(Explain("Напрямую — без Steam, для одного друга. "+(HasSteam(pack)?"Steam можно попробовать, если прямая связь не проходит.":"Потребуются совместимые версии игры.")),0,14));
        d.Children.Add(Gap(Line(ActionButton("Открыть чаты",()=>{Dismiss();Go(13);}),Gap(ActionButton("Тест сети",DirectInfo),8),Gap(ActionButton("Закрыть",Dismiss),8)),0,16));
    }
    void DirectSetup(Pack p){
        if(social?.Registered!=true||!cfg.SocialEnabled){
            Notice("Сначала войди в «Друзья»","Войди в профиль 8to1 и добавь друга. Затем вернись на главную.",()=>Go(13));return;
        }
        var d=Dialog("Напрямую   /   "+p.Name,790);
        void Step(string number,string line){
            var t=Explain(line,ink);t.Width=660;
            d.Children.Add(Gap(Line(Text(number,20,accent),Gap(t,16)),0,14));
        }
        bool forge=SteamPack(p),modern=ModernLan(p.Version,p.Kind);
        Step("01",forge?"Проверим LAN Server Properties 1.0. Если мода нет, скачаем его с CurseForge. Друг получит такой же мод при входе.":modern?"Установим LAN Properties с Modrinth. Друг получит мод при принятии приглашения.":WorldBridge.Supports(p)?"Установим встроенный мод 8to1 Invite. Друг получит его при принятии приглашения.":"Запусти сборку. У друга должна быть такая же версия игры и загрузчик.");
        Step("02",WorldBridge.Supports(p)?"Зайди в одиночный мир. Когда друг подключится, мир откроется для локальной сети.":"Зайди в свой мир → Esc → Открыть для сети. "+(forge?"Online Mode проверяет игровые аккаунты. В режиме OFF любой в локальной сети может зайти под чужим ником. ":"")+"Подтверди открытие мира.");
        Step("03","Нажми "+Shortcut+" → выбери друга → Напрямую → Пригласить. Друг увидит твой IP. Оставь 8to1 открытым.");
        var state=Explain("Используй доверенную сеть. Отключи e4mc и Steam P2P для этой сборки.",accent);
        d.Children.Add(Gap(state,0,14));
        var start=ActionButton(running?"Перейти к друзьям":"Подготовить и играть",()=>{
            if(running&&WorldBridge.Supports(p)&&!WorldBridge.Active(game)){JoinAfterExit(p,null);return;}
            if(running){Dismiss();Go(13);return;}
            Dismiss();RunGame(p,true,lanHost:WorldBridge.Supports(p)||modern);
        },true);
        if(running&&playingPack!=p.Id){state.Text="Сначала закрой другую сборку Minecraft.";start.IsEnabled=false;}
        else if(running&&WorldBridge.Supports(p)&&!WorldBridge.Active(game)){state.Text="Мод заработает после перезапуска сборки.";start.Content=Text("Подготовить после выхода",16,onAccent);}
        else if(forge){
            try{
                ValidateFolder(p);
                bool ok=LanSupport.Check(p.Folder);
                if(running&&(!ok||playingPack!=p.Id)){state.Text="Сначала выйди из Minecraft и снова нажми «С другом».";start.IsEnabled=false;}
                else state.Text=ok?"LAN Server Properties 1.0 установлен.":"Перед запуском установим LAN Server Properties 1.0.";
            }catch(Exception e){state.Text=e is IOException?e.Message:"Проверь папку сборки.";start.IsEnabled=false;}
        }
        d.Children.Add(Gap(Line(start,Gap(ActionButton("К модам",()=>{Dismiss();Go(3);}),8),Gap(ActionButton("Назад",()=>Together(p)),8)),0,14));
    }
}
