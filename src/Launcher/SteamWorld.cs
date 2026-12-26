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
    const string SteamProject="hFGnaYez", SteamRelease="wO2nMHjh";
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
        if(File.GetLastWriteTimeUtc(path)<started)return null;
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        stream.Position=Math.Max(0,stream.Length-262144);
        using var reader=new StreamReader(stream);
        string? address=null;
        while(reader.ReadLine() is {} line){
            if(line.Contains("Stopping server")||line.Contains("LAN fallback")||line.Contains("Starting integrated minecraft server"))address=null;
            if(SteamAddress(line) is {} found)address=found;
        }
        return address;
    }
    static void CheckSteamPack(Pack p){
        if(!SteamPack(p))throw new IOException("Нужна сборка Forge 1.12.2.");
        if(!SteamOpen())throw new IOException("Открой Steam и войди в аккаунт до запуска игры.");
        if(TunnelFile(p) is {} file&&file.EndsWith(".jar",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Отключи e4mc в модах этой сборки, чтобы не открывать два подключения.");
    }
    async Task EnsureSteam(Pack p,IProgress<(string Text,double Percent)> progress,CancellationToken ct){
        CheckSteamPack(p);
        progress.Report(("Проверяем LAN Server Properties",12));
        await LanSupport.Install(p.Folder,ct);
        var dir=System.IO.Path.Combine(p.Folder,"mods");
        if(Directory.Exists(dir)&&Directory.EnumerateFiles(dir,"multiplayer-*.jar.disabled").Any())
            throw new IOException("Включи Steam P2P Multiplayer в модах сборки.");
        var ids=new List<string>();
        await ModInstaller.InstallAsync(SteamProject,"mod",p.Version,p.Kind,p.Folder,new TransferProgress(progress),ct,ids,SteamRelease);
        cfg.Projects[p.Id]=cfg.Projects.GetValueOrDefault(p.Id,[]).Concat(ids).Distinct().ToList();
        Save();
    }
    void SteamHost(Pack p){
        var d=Dialog("Играть с другом   /   Steam");
        d.Children.Add(Explain("У обоих игроков должны быть запущены Steam и Forge 1.12.2. 8to1 установит Steam P2P и LAN Server Properties. Отключи e4mc.\n\nВ мире нажми Esc → Открыть для сети. Выбери Online Mode до открытия мира. В OFF аккаунты не проверяются, ник можно подменить. Приглашай только знакомых через Shift + Tab. Чтобы закрыть доступ, выйди из мира."));
        d.Children.Add(Gap(Line(ActionButton("Установить и играть",()=>{
            if(running){Notice("Игра запущена","Для установки обоих модов выйди из Minecraft и снова нажми «Установить и играть».");return;}
            Dismiss();RunGame(p,true,steamHost:true);
        },true),Gap(ActionButton("Назад",Dismiss),8)),0,16));
    }
    void JoinAfterExit(Pack p,Invite invite){
        if(!running){Dismiss();RunGame(p,true,null,invite);return;}
        var dialog=Dialog("Приглашение принято");
        var owner=popup;
        dialog.Children.Add(Explain("Сохрани мир и выйди из Minecraft. Оставь 8to1 открытым. После выхода запустится «"+p.Name+"» с подключением к другу."));
        dialog.Children.Add(Gap(ActionButton("Отменить",Dismiss),0,14));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
        timer.Tick+=(_,_)=>{
            if(owner!=popup||!IsLoaded||waitingClose||closingFriends){timer.Stop();return;}
            if(game!=null)return;
            timer.Stop();
            if(lastGameExit!=0||!cfg.Packs.Contains(p)){Notice("Запуск отменён","Проверь сборку и открой приглашение заново.");return;}
            Dismiss();RunGame(p,true,null,invite);
        };
        dialog.Unloaded+=(_,_)=>timer.Stop();timer.Start();
    }
}
