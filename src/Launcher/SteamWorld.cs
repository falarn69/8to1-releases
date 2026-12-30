using System.IO;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    const string SteamTitle="Steam P2P   /   Forge 1.12.2";
    const string SteamAccept="Принять и установить мод";
    const string SteamProject="hFGnaYez";
    static readonly Dictionary<(string Version,string Kind),string> SteamBuilds=new(){
        [("1.12.2","forge")]="wO2nMHjh",
        [("1.16.5","forge")]="LmFR9w5Z",[("1.16.5","fabric")]="ItNr6s92",
        [("1.18.2","forge")]="79txYVhq",[("1.18.2","fabric")]="Y94KwbsT",
        [("1.19.2","forge")]="R4Pret4r",[("1.19.2","fabric")]="jwVkdC0l",
        [("1.20.1","forge")]="cl3DPpaW",[("1.20.1","fabric")]="112lMA8y",
        [("1.21.1","fabric")]="gwT0RB82",[("1.21.1","neoforge")]="rPmWbhoA",
        [("1.21.11","fabric")]="RfaCRCde",[("1.21.11","neoforge")]="uFMuWTrQ",
        [("26.3","fabric")]="91mVlyrC",[("26.3","neoforge")]="zAAdmSlg",
        [("26.4","fabric")]="UNr73Ca1",[("26.4","neoforge")]="XldqXX7E",
        [("26.4.1","fabric")]="UNr73Ca1",[("26.4.1","neoforge")]="XldqXX7E"
    };
    internal static bool SteamNeo(string version)=>SteamBuilds.ContainsKey((version,"neoforge"));
    static bool HasSteam(Pack p)=>SteamBuilds.ContainsKey((p.Version,p.Kind));
    static string SteamLabel(Pack p)=>p.Kind switch{"forge"=>"Forge","fabric"=>"Fabric",_=>"NeoForge"}+" "+p.Version;
    static string SteamPayload(Pack pack,string address)=>address+"\n"+pack.Version+"\nsteam-p2p"+(SteamPack(pack)?"":"\n"+pack.Kind);
    static string SteamKind(string[] parts){
        if(parts.Length==2)return "";
        if(parts.Length is not(3 or 4)||parts[2]!="steam-p2p")throw new IOException("Некорректное приглашение.");
        string kind=parts.Length==3&&parts[1]=="1.12.2"?"forge":parts.Length==4?parts[3]:"";
        if(!SteamBuilds.ContainsKey((parts[1],kind))||SteamAddress("[CHAT] World open: "+parts[0])!=parts[0])throw new IOException("Неверный адрес или версия Steam.");
        return kind;
    }
    bool openingSteam;
    async Task<string> PublishSteam(Pack pack){
        CheckSteamPack(pack);
        if(openingSteam)throw new IOException("Уже открываем мир.");
        var child=game;
        if(!running||child==null||child.HasExited||playingPack!=pack.Id)throw new IOException("Сначала загрузи одиночный мир.");
        openingSteam=true;
        try{
            var address=SteamWorld(pack,gameStartedUtc);
            if(address!=null)return address;
            if(!WorldBridge.Active(child)||!Directory.EnumerateFiles(Path.Combine(pack.Folder,"mods"),"multiplayer-*.jar").Any())
                throw new IOException("Перезапусти сборку через «С другом» → Steam.");
            using var timeout=new CancellationTokenSource(40000);
            await WorldBridge.Open(child,timeout.Token);
            for(int i=0;i<100&&game==child&&!child.HasExited;i++){
                await Task.Delay(250,timeout.Token);
                address=SteamWorld(pack,gameStartedUtc);
                if(address!=null)return address;
                if(i%10==0 && !SteamOpen())throw new IOException("Steam закрылся. Открой Steam и перезапусти сборку.");
            }
            throw new IOException("Steam не выдал адрес. Проверь вход в Steam и попробуй открыть мир через Esc.");
        }catch(OperationCanceledException){throw new IOException("Steam не ответил вовремя. Повтори приглашение.");}
        finally{openingSteam=false;}
    }

    static bool SteamPack(Pack p)=>p.Version=="1.12.2"&&p.Kind=="forge";
    static bool SteamOpen(){
        var processes=Process.GetProcessesByName("steam");
        foreach(var process in processes)process.Dispose();
        return processes.Length>0;
    }
    static string? SteamAddress(string line){
        var chat=line.IndexOf("[CHAT] ",StringComparison.Ordinal);
        if(chat<0)return null;
        var clean=Regex.Replace(line[(chat+7)..],"§.","").Trim();
        var match=Regex.Match(clean,@"^(?:\[multiplayer\]\s*)?World open:\s*(10(?:\.\d{1,3}){3}):(20\d{3})\b",RegexOptions.IgnoreCase);
        if(!match.Success||!System.Net.IPAddress.TryParse(match.Groups[1].Value,out var ip)||ip.ToString()!=match.Groups[1].Value)return null;
        int port=int.Parse(match.Groups[2].Value);
        return port<=20255?ip+":"+port:null;
    }
    static string? SteamWorld(Pack pack,DateTime started){
        var path=System.IO.Path.Combine(pack.Folder,"logs","latest.log");
        if(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<started)return null;
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        stream.Position=Math.Max(0,stream.Length-262144);
        using var reader=new StreamReader(stream);
        string? address=null;
        while(reader.ReadLine() is {} line){
            if(line.Contains("Stopping server")||line.Contains("LAN fallback")||line.Contains("Stopping integrated server")||line.Contains("[multiplayer] World closed")||line.Contains("Starting integrated minecraft server"))address=null;
            if(SteamAddress(line) is {} found)address=found;
        }
        return address;
    }
    static void CheckSteamPack(Pack p){
        if(!HasSteam(p))throw new IOException("Для этой сборки нет Steam P2P. Выбери «Напрямую».");
        if(!SteamOpen())throw new IOException("Открой Steam и войди в аккаунт до запуска игры.");
        if(TunnelFile(p) is {} file&&file.EndsWith(".jar",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Отключи e4mc в модах этой сборки, чтобы не открывать два подключения.");
    }
    async Task EnsureSteam(Pack p,IProgress<(string Text,double Percent)> progress,CancellationToken ct){
        CheckSteamPack(p);
        await InstallSteamFiles(p,progress,ct);
    }
    async Task InstallSteamFiles(Pack p,IProgress<(string Text,double Percent)> progress,CancellationToken ct){
        progress.Report(("Готовим Steam P2P",12));
        ValidateFolder(p);
        var dir=System.IO.Path.Combine(p.Folder,"mods");
        if(Directory.Exists(dir)&&Directory.EnumerateFiles(dir,"multiplayer-*.jar.disabled").Any())
            throw new IOException("Включи Steam P2P Multiplayer в модах сборки.");
        var ids=new List<string>();
        await ModInstaller.InstallAsync(SteamProject,"mod",p.Version,p.Kind,p.Folder,new TransferProgress(progress),ct,ids,SteamBuilds[(p.Version,p.Kind)]);
        WorldBridge.Install(p,true);
        cfg.Projects[p.Id]=cfg.Projects.GetValueOrDefault(p.Id,[]).Concat(ids).Distinct().ToList();
        Save();
    }
    void SteamHost(Pack p){
        var d=Dialog("Играть с другом   /   Steam");
        d.Children.Add(Explain(SteamLabel(p)+"   /   Оба войдите в Steam. 8to1 установит Multiplayer и мод приглашений. Отключи e4mc.\n\nЗайди в одиночный мир, открой чат 8to1 и нажми «Через Steam». Мир откроется для локальной сети. Передавай адрес только знакомым. Чтобы закрыть доступ, выйди из мира."));
        d.Children.Add(Gap(Line(ActionButton("Установить и играть",()=>{
            if(running){Notice("Игра запущена","В открытом мире выбери друга в игровом чате и нажми «Через Steam». Для установки модов сначала выйди из игры.");return;}
            Dismiss();RunGame(p,true,steamHost:true);
        },true),Gap(ActionButton("Назад",Dismiss),8)),0,16));
    }
    void JoinAfterExit(Pack p,Invite? invite){
        void Start(){Dismiss();RunGame(p,true,null,invite,lanHost:invite==null);}
        if(!running){Start();return;}
        var dialog=Dialog(invite==null?"Подготовка игры с другом":"Приглашение принято");
        var owner=popup;
        dialog.Children.Add(Explain(invite==null?"Сохрани мир и выйди из Minecraft. 8to1 сам установит моды и запустит сборку снова. Затем открой мир и пригласи друга.":"Сохрани мир и выйди из Minecraft. Оставь 8to1 открытым. После выхода запустится «"+p.Name+"» с подключением к другу."));
        dialog.Children.Add(Gap(ActionButton("Отменить",Dismiss),0,14));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
        timer.Tick+=(_,_)=>{
            if(owner!=popup||!IsLoaded||waitingClose||closingFriends){timer.Stop();return;}
            if(game!=null)return;
            timer.Stop();
            if(lastGameExit!=0||!cfg.Packs.Contains(p)){Notice("Запуск отменён","Проверь сборку и открой приглашение заново.");return;}
            Start();
        };
        dialog.Unloaded+=(_,_)=>timer.Stop();timer.Start();
    }
}
