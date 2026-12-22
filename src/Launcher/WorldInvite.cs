using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    sealed record HostPlan(Pack Pack,string? Release,Guid Bond,string Friend,Action<string,string,string> Send);
    DateTime gameStartedUtc;

    async Task InstallTunnel(Pack p,string release,IProgress<(string Text,double Percent)> progress,CancellationToken ct){
        ValidateFolder(p);
        if(TunnelFile(p) is {} existing){
            if(existing.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase))throw new IOException("Сначала включи e4mc в списке модов.");
            return;
        }
        var tracked=new List<string>();
        await ModInstaller.InstallAsync(TunnelProject(p),"mod",p.Version,p.Kind,p.Folder,new TransferProgress(progress),ct,tracked,release);
        cfg.Projects[p.Id]=cfg.Projects.GetValueOrDefault(p.Id,[]).Concat(tracked).Distinct().ToList();
        Save();
    }

    async void PrepareWorld(Pack p,string friend,Action<string,string,string> send){
        var d=Dialog("Мой мир   /   "+friend,808);
        var owner=popup;
        d.Children.Add(Text(p.Name+"   /   "+p.Version+"   /   "+Loader(p)+"   /   "+TunnelName(p),16,accent));
        d.Children.Add(Gap(Explain("e4mc нужен только хозяину. После запуска выбери свой мир и нажми Esc → Открыть для сети. Вернись в 8to1 и подтверди отправку адреса.",ink),0,16));
        d.Children.Add(Gap(Explain("С e4mc открытие для сети делает мир доступным через интернет. Адрес сохранится в чате. Передавай его только знакомым. Чтобы закрыть доступ, выйди из мира. Локальный аккаунт может не пройти проверку сессии."),0,14));
        var state=Explain("Проверяем совместимость…",accent);d.Children.Add(Gap(state,0,16));
        var actions=Line(ActionButton("Назад",()=>InviteFriend(send,friend)),Gap(ActionButton("Закрыть",Dismiss),8));
        d.Children.Add(Gap(actions,0,16));
        var bond=selectedFriend;
        if(p.Kind=="vanilla"||GameEngine.IsHistorical(p.Version)){
            state.Text="Нужна совместимая сборка Fabric, Forge или NeoForge. Существующий мир не переносится автоматически.";return;
        }
        if(Busy){state.Text="Дождись завершения загрузок.";return;}
        try{
            ValidateFolder(p);
            var file=TunnelFile(p);
            if(file?.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase)==true){
                state.Text="Мод уже скачан. Включи e4mc в списке модов и перезапусти игру.";return;
            }
            string? release=null;
            if(file==null){
                using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
                var mod=await TunnelRelease(p,timeout.Token);
                if(owner!=popup)return;

                if(mod==null){state.Text="Нет стабильного e4mc под эту версию и загрузчик. Можно отправить адрес готового сервера.";return;}
                release=mod.Id;file=mod.Filename;
            }
            var plan=new HostPlan(p,release,bond,friend,send);
            if(running&&release==null&&playingPack==p.Id){WorldAddress(plan);return;}
            state.Text=(release==null?"Уже установлен   /   ":"С Modrinth   /   ")+file+
                (running?"\nСначала сохрани мир и закрой Minecraft. После выхода игра запустится снова.":"");
            var label=running?"Установить и перезапустить":release==null?"Запустить игру":"Установить и играть";
            actions.Children.Insert(0,Gap(ActionButton(label,()=>StartHost(plan),true),0,0,8));
        }catch(Exception e){if(owner==popup)state.Text=e is InvalidDataException?e.Message:SafeMessage(e);}
    }

    void StartHost(HostPlan plan){
        if(!running){
            if(cfg.Packs.Contains(plan.Pack))RunGame(plan.Pack,true,null,null,false,plan);
            return;
        }
        var d=Dialog("Ожидаем выхода из игры");
        var owner=popup;
        d.Children.Add(Explain("Сохрани мир и полностью закрой Minecraft. Оставь 8to1 открытым. Установим e4mc и снова запустим «"+plan.Pack.Name+"».",ink));
        d.Children.Add(Gap(ActionButton("Отменить перезапуск",Dismiss),0,18));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
        timer.Tick+=(_,_)=>{
            if(owner!=popup||!IsLoaded||waitingClose||closingFriends){timer.Stop();return;}
            if(game!=null)return;
            timer.Stop();
            if(lastGameExit!=0){Notice("Перезапуск отменён","Игра завершилась с ошибкой. Проверь сборку.");return;}
            Dismiss();StartHost(plan);
        };
        d.Unloaded+=(_,_)=>timer.Stop();timer.Start();
    }
    int lastGameExit;

    static string? WorldDomain(string line){
        if(!line.Contains("e4mc",StringComparison.OrdinalIgnoreCase)||line.Contains("[CHAT] <"))return null;
        var match=Regex.Match(line,@"(?<![\w.@-])[a-zA-Z0-9-]{1,63}(?:\.[a-zA-Z0-9-]{1,63})*\.e4mc\.(?:link|net)(?![\w.-])",RegexOptions.IgnoreCase);
        return match.Success?match.Value.ToLowerInvariant():null;
    }
    static string? DetectWorld(Pack p,DateTime since){
        try{
            var path=System.IO.Path.Combine(p.Folder,"logs","latest.log");
            if(File.GetLastWriteTimeUtc(path)<since)return null;
            using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            file.Position=Math.Max(0,file.Length-65536);
            using var reader=new StreamReader(file);
            string? found=null;
            while(reader.ReadLine() is {} line)
                if(line.Length<=2048&&WorldDomain(line) is {} address)found=address;
            return found;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return null;
    }
    void WorldAddress(HostPlan plan){
        if(plan.Bond!=selectedFriend||current!=13||!running||playingPack!=plan.Pack.Id)return;
        var d=Dialog("Пригласить   /   "+plan.Friend,730);
        var owner=popup;
        d.Children.Add(Explain("Открой свой мир → Esc → Открыть для сети. Ищем адрес e4mc в локальном журнале игры. Если он не появился, вставь домен из игрового чата.",ink));
        var field=Field("","Домен мира");field.MaxLength=253;d.Children.Add(Gap(field,0,16));
        var state=Explain("Перед отправкой сверь адрес с сообщением в игре. Домен публичный и сохранится в чате.",muted);d.Children.Add(Gap(state,0,12));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        bool reading=false;
        async void Find(){
            if(reading||!string.IsNullOrEmpty(field.Text)||!running||playingPack!=plan.Pack.Id)return;
            reading=true;
            var since=gameStartedUtc;
            var domain=await Task.Run(()=>DetectWorld(plan.Pack,since));
            reading=false;
            if(owner==popup&&since==gameStartedUtc&&domain!=null&&field.Text.Length==0){field.Text=domain;timer.Stop();}
        }
        timer.Tick+=(_,_)=>Find();timer.Start();Find();d.Unloaded+=(_,_)=>timer.Stop();
        d.Children.Add(Gap(Line(ActionButton("Пригласить",()=>{
            if(plan.Bond!=selectedFriend){state.Text="Чат изменился. Открой приглашение заново.";return;}
            if(!running||playingPack!=plan.Pack.Id){state.Text="Игра закрыта. Сначала открой мир.";return;}
            try{
                var val=Invite.Parse(field.Text,plan.Pack.Version);
                plan.Send("Мой мир   /   "+val.Version+"   /   "+Loader(plan.Pack),"join",val.Address+"\n"+val.Version);
            }catch(IOException ex){state.Text=ex.Message;}
        },true),Gap(ActionButton("Вставить",()=>{try{field.Text=Clipboard.GetText().Trim();}catch{state.Text="Вставь адрес вручную.";}}),8),Gap(ActionButton("Закрыть",Dismiss),8)),0,16));
    }
}