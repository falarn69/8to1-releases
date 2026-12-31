using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
namespace LauncherLab;

public partial class MainWindow
{
    CancellationTokenSource? directLife;
    string directState="";
    int pendingGuestPort;
    Action<string>? directDisplay;
    const string RelayInfo="С резервом   /   Если прямой маршрут недоступен, игра пойдёт через Supabase. До 64 МБ или 18 000 пакетов в каждую сторону. Возможны задержки. Нужна версия 0.16.0 у обоих.";
    const string DirectPrefix="8to1-direct-v1";
    const string DirectHelp="Тест использует Supabase и STUN Google / Cloudflare.\n1. У обоих должна быть одна версия игры и совместимые моды. Если мир не открылся автоматически, открой его через Esc. Отключите Steam P2P и e4mc для этой сборки.\n2. Разрешите 8to1 в брандмауэре для доверенной сети. Не отключайте защиту. Попробуйте без VPN или через другую сеть.\n3. Если нет прямого маршрута, отправьте приглашение «С резервом» или выберите Steam на поддерживаемой версии.\n4. Invalid session — ошибка входа Minecraft. Проверьте игровой аккаунт. Смена сети её не исправит.";
    static readonly string directLog=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"8to1","direct-last.txt");
    void DirectStatus(string value){
        directState=value;directDisplay?.Invoke(value);
        try{File.AppendAllText(directLog,DateTime.Now.ToString("HH:mm:ss")+" "+value+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void OpenDirectLog(){
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe")){UseShellExecute=false,ArgumentList={directLog}});}
        catch{Notify("Отчёт","%LOCALAPPDATA%\\8to1\\direct-last.txt");}
    }
    void DirectInfo(){
        HideChat(false);WindowState=WindowState.Normal;Show();Activate();
        var d=Dialog("Напрямую   /   Диагностика",780);
        var label=Explain(directState.Length==0?"Нет активной связи":directState,accent);
        d.Children.Add(label);
        if(directLife!=null)
        {
            void Update(string status)=>label.Text=status;
            directDisplay+=Update;
            d.Unloaded+=(_,_)=>directDisplay-=Update;
        }
        d.Children.Add(Gap(Explain(DirectHelp),0,12));
        if(pendingGuestPort>0){
            string address="127.0.0.1:"+pendingGuestPort;
            d.Children.Add(Gap(Explain("Если игра осталась в меню, заверши первоначальную настройку. Затем открой «Сетевая игра» → «Прямое подключение» и вставь "+address+". Адрес действует только на этом компьютере до конца приглашения."),0,10));
            d.Children.Add(Gap(ActionButton("Скопировать адрес",()=>{
                if(pendingGuestPort==0||address!="127.0.0.1:"+pendingGuestPort){label.Text="Приглашение завершено";return;}
                try{Clipboard.SetText(address);label.Text="Адрес скопирован";}catch{label.Text=address;}
            }),0,8));
        }
        var row=Line(ActionButton("Закрыть",Dismiss));
        if(directLife==null){
            var probe=ActionButton("Тест сети",()=>{});
            probe.Click+=async (_,_)=>{
                probe.IsEnabled=false;
                using var limit=new CancellationTokenSource(15000);
                try{
                    label.Text="Проверяю сетевой модуль…";await DirectSelfTest.Run(limit.Token);label.Text="Проверяю Supabase…";
                    using var signal=new DirectSignal(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
                    await signal.Join(Social.Production.Reference,Social.Production.Key,limit.Token);
                    label.Text="Supabase работает. Проверяю STUN…";
                    using var rtc=new DirectPipe();
                    var sdp=await rtc.Describe(null,limit.Token);
                    label.Text=sdp.Contains(" typ srflx ")?"Supabase и STUN доступны. NAT проверяется в паре.":"Supabase доступен. STUN не вернул внешний адрес. Попробуйте подключиться или сменить сеть.";
                }catch{label.Text+=" Нет ответа. Проверь интернет или попробуй другую сеть.";}
                finally{probe.IsEnabled=true;}
            };
            row.Children.Add(Gap(probe,8));
        }
        if(directLife==null)
        {
            var relay=ActionButton("Тест резерва",()=>{});
            relay.Click+=async (_,_)=>{
                relay.IsEnabled=false;
                using var limit=new CancellationTokenSource(22000);
                try
                {
                    label.Text="Проверяю резерв через Supabase на тестовых данных…";
                    await Task.Run(()=>DirectSelfTest.Relay(limit.Token));
                    label.Text="Резерв работает на этом компьютере. Оба игрока могут проверить его до приглашения.";
                }
                catch{label.Text="Резерв недоступен. Проверь интернет или попробуй Steam.";}
                finally{relay.IsEnabled=true;}
            };
            row.Children.Add(Gap(relay,8));
        }
        if(directLife!=null)row.Children.Add(Gap(ActionButton("Отключить",()=>{directLife?.Cancel();Dismiss();}),8));
        if(File.Exists(directLog))row.Children.Add(Gap(ActionButton("Отчёт",()=>OpenDirectLog()),8));
        d.Children.Add(Gap(row,0,14));
    }
    void DirectOffer(Social api,Guid bond,string friend){
        if(directLife!=null){DirectInfo();return;}
        var pack=cfg.Packs.FirstOrDefault(x=>x.Id==playingPack);
        if(pack==null||!running){Notice("Напрямую","Запусти игру и открой мир для сети.");return;}
        if(SteamPack(pack)){
            try{
                if(!LanSupport.Check(pack.Folder)){Notice("Нужен мод для игры вдвоём","Выйди из Minecraft. На главной нажми «С другом» → «Напрямую» → «Подготовить и играть».");return;}
            }catch(IOException ex){Notice("Проверь моды",ex.Message);return;}

        }
        var d=Dialog("Напрямую   /   "+friend,760);
        if(WorldBridge.Supports(pack)&&!WorldBridge.Active(game)){
            d.Children.Add(Explain("В этом запуске нет 8to1 Invite. Для автоматического открытия мира нужно один раз перезапустить сборку. Можно также открыть мир через Esc и отправить приглашение вручную."));
            d.Children.Add(Gap(ActionButton("Подготовить после выхода из игры",()=>JoinAfterExit(pack,null),true),0,12,0,14));
        }
        if(WorldBridge.Supports(pack)&&WorldBridge.Active(game))
            d.Children.Add(Explain("При подключении друга 8to1 откроет твой одиночный мир для локальной сети. Друг увидит твой IP. Проверка сессии Minecraft сохраняется. Чтобы закрыть доступ, выйди из мира. Приглашай только знакомых."));
        else d.Children.Add(Explain("Только для знакомых. Друг увидит твой IP. Для поиска маршрута используются STUN Google и Cloudflare. Адреса не пишутся в чат. Приглашение действует 3 минуты для одного соединения.\n\nОткрой мир для сети. В локальной сети мир также виден. Используй доверенную сеть. Отключи e4mc и Steam P2P. Проверка сессии Minecraft сохраняется."));
        d.Children.Add(Gap(Explain(RelayInfo),0,12));
        d.Children.Add(Gap(Line(ActionButton("С резервом",()=>{
            Dismiss();
            if(running&&playingPack==pack.Id&&api==social)DirectConnect(pack,api,bond,null,true);
        },true),Gap(ActionButton("Пригласить напрямую",()=>{
            Dismiss();
            if(running&&playingPack==pack.Id&&api==social)DirectConnect(pack,api,bond,null);
        }),8),Gap(ActionButton("Назад",Dismiss),8)),0,16));
    }
    void DirectAccept(string payload,Social.Letter letter,Guid bond){
        var fields=payload.Split('\n');
        bool reserve=fields.Length==5&&fields[4]=="reserve";
        if((fields.Length!=4&&!reserve)||fields[0]!=DirectPrefix||fields[3].Length!=64||!fields[3].All(Uri.IsHexDigit)||letter.author==social?.Me||
           DateTimeOffset.UtcNow-letter.sent>TimeSpan.FromMinutes(3)){
            Notice("Приглашение недоступно","Попроси друга отправить новое приглашение.");return;
        }
        var d=Dialog("Прямое соединение",850);
        if(reserve)d.Children.Add(Explain(RelayInfo,accent));
        d.Children.Add(Explain("Minecraft "+fields[1]+"   /   "+fields[2]+"\nДруг увидит твой IP. Поиск маршрута через STUN Google и Cloudflare. Принимай только приглашения знакомых. Проверка входа Minecraft сохраняется."));
        if(fields[1]=="1.12.2"&&fields[2]=="forge")
            d.Children.Add(Gap(Explain("Нажми «Принять». Проверим LAN Server Properties 1.0, при необходимости скачаем его с CurseForge и запустим игру.",accent),0,12));
        if(DirectPack(fields[1],fields[2])&&!(fields[1]=="1.12.2"&&fields[2]=="forge"))
            d.Children.Add(Explain("Установим моды для сети. Остальные моды сборки должны совпадать у обоих игроков."));
        var list=List(d,164);
        if(fields[1]=="1.12.2"&&fields[2]=="forge"){
            var recommended=SuggestedWorld();
            list.Children.Add(ActionButton(recommended==null?"Принять и создать сборку":"Принять и играть   /   "+recommended.Name,()=>{
                try{
                    var selected=recommended??CreatePairWorld();
                    JoinAfterExit(selected,new Invite("127.0.0.1",0,selected.Version){DirectSecret=fields[3],DirectBond=bond,AllowRelay=reserve});
                }catch(Exception e){Notice("Подготовка игры",SafeMessage(e));}
            },true));
        }
        foreach(var p in cfg.Packs.Where(p=>p.Version==fields[1]&&p.Kind==fields[2]&&(!SteamPack(p)||PairRank(p)>0&&p!=SuggestedWorld()))){
            list.Children.Add(Gap(ActionButton("Принять   /   "+p.Name,()=>{
                JoinAfterExit(p,new Invite("127.0.0.1",0,p.Version){DirectSecret=fields[3],DirectBond=bond,AllowRelay=reserve});
            },true),0,8));
        }
        if(list.Children.Count==0&&DirectPack(fields[1],fields[2]))list.Children.Add(ActionButton("Создать сборку и подключиться",()=>{
                try{
                    var p=NewDirectPack(fields[1],fields[2]);
                    JoinAfterExit(p,new Invite("127.0.0.1",0,p.Version){DirectSecret=fields[3],DirectBond=bond,AllowRelay=reserve});
                }catch(Exception e){Notice("Сборка",SafeMessage(e));}
            },true));
        if(list.Children.Count==0)list.Children.Add(Explain("Сначала установи такую же версию и загрузчик, как у друга."));
        d.Children.Add(ActionButton("Закрыть",Dismiss));
    }
    async void DirectConnect(Pack pack,Social api,Guid bond,string? secret,bool reserve=false){
        if(directLife!=null){DirectInfo();return;}
        using var life=new CancellationTokenSource();
        directLife=life;
        var host=secret==null;
        var pid=host?game!.Id:0;
        try{File.WriteAllText(directLog,"8to1 0.16.1 / "+(host?"Хозяин":"Гость")+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
        var phase="Проверка дружбы";
        DirectStatus(reserve?"Режим · с резервом":"Режим · только напрямую");
        void State(string s){phase=s;DirectStatus(s);}
        try{
            State(phase);
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            var ct=timeout.Token;
            timeout.CancelAfter(15000);
            async Task CheckBond(){
                var view=await api.Snapshot(bond);
                if(api!=social||!cfg.SocialEnabled||!view.links.Any(x=>x.id==bond&&x.accepted&&x.blocked_by==null))throw new IOException();
                ct.ThrowIfCancellationRequested();
            }
            await CheckBond();
            if(!host&&(WorldBridge.Supports(pack)||ModernLan(pack.Version,pack.Kind))){
                State("Проверка LAN и 8to1 Invite");
                if(popup==null)Notify("Готовим сборку","Проверяем мод для сети");
                ValidateFolder(pack);
                timeout.CancelAfter(90000);
                await PrepareLan(pack,ct);
                timeout.CancelAfter(15000);
            }
            int port=0;
            if(host){
                State("Проверка порта мира");
                if(!SteamPack(pack)&&!(WorldBridge.Supports(pack)&&WorldBridge.Active(game)))port=WorldPort.Find(pack.Folder,pid,gameStartedUtc);
                if(!SteamPack(pack)&&port==0&&!(WorldBridge.Supports(pack)&&WorldBridge.Active(game))){State("Открой мир для сети и повтори приглашение");throw new IOException();}
                var mods=System.IO.Path.Combine(pack.Folder,"mods");
                if(Directory.Exists(mods)&&Directory.EnumerateFiles(mods,"*.jar").Any(f=>System.IO.Path.GetFileName(f).StartsWith("e4mc",StringComparison.OrdinalIgnoreCase)||System.IO.Path.GetFileName(f).StartsWith("multiplayer-",StringComparison.OrdinalIgnoreCase))){
                    State("Отключи e4mc и Steam P2P перед прямой игрой");throw new IOException();
                }
            }
            if(host&&SteamPack(pack)){
                State("Открываем мир для друга");
                timeout.CancelAfter(14000);
                try{port=await WorldBridge.Open(game!,ct);}
                catch(IOException ex){State(ex.Message);throw;}
                timeout.CancelAfter(20000);
            }
            State("Связь с Supabase");
            secret??=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            using var rtc=new DirectPipe();
            IWorldLink pipe=rtc;
            bool hasDescription=true;
            async Task<string> Describe(string? offer)
            {
                if(offer=="")return "";
                using var gather=CancellationTokenSource.CreateLinkedTokenSource(ct);
                if(reserve)gather.CancelAfter(8500);
                try{return await rtc.Describe(offer,gather.Token);}
                catch(OperationCanceledException) when(reserve&&!ct.IsCancellationRequested){return "";}
            }
            using var signal=new DirectSignal(secret);
            {
                await signal.Join(Social.Production.Reference,Social.Production.Key,ct);
                if(host){
                    await api.Change("letters",new{bond,body=(reserve?"Напрямую с резервом   /   ":"Напрямую   /   ")+pack.Version+"   /   "+Loader(pack),kind="join",attachment=string.Join("\n",DirectPrefix,pack.Version,pack.Kind,secret)+(reserve?"\nreserve":"")});
                    State("Ждём принятия приглашения · 3 мин");
                    timeout.CancelAfter(TimeSpan.FromMinutes(3));
                    await signal.Wait("ready",ct);
                    timeout.CancelAfter(50000);
                    State("Поиск маршрута");
                    await CheckBond();
                    var description=await Describe(null);
                    await signal.Send("offer",description,ct);
                    var answer=await signal.Wait("answer",ct);
                    hasDescription=description.Length>0&&answer.Length>0;
                    if(hasDescription)rtc.Answer(answer);
                }else{
                    State("Ожидание ответа хозяина");
                    timeout.CancelAfter(90000);
                    await signal.Send("ready","",ct);
                    var offer=await signal.Wait("offer",ct);
                    State("Поиск маршрута");
                    var answer=await Describe(offer);
                    hasDescription=answer.Length>0;
                    await signal.Send("answer",answer,ct);
                }
                State("Проверка UDP и NAT");
                timeout.CancelAfter(20000);
                if(reserve)
                {
                    timeout.CancelAfter(30000);
                    pipe=await TogetherRelay.SelectRoute(rtc,signal,host,hasDescription,ct);
                    if(pipe!=rtc)State("Прямой маршрут недоступен · включён резерв Supabase");
                }
                else await rtc.Ready(ct);
                if(pipe==rtc)signal.Dispose();
            }
            State(pipe==rtc?"Маршрут готов · ждём Minecraft":"Резерв Supabase готов · ждём Minecraft");
            if(!host&&popup==null)Notify("Напрямую",pipe==rtc?"Маршрут готов. Запускаем игру.":"Включён резерв Supabase. Запускаем игру.");
            timeout.CancelAfter(TimeSpan.FromMinutes(8));
            using var listener=host?null:new TcpListener(IPAddress.Loopback,0);
            using var socket=new TcpClient();
            if(host){
                await pipe.WaitClient(ct);
                await CheckBond();
                if(port==0&&WorldBridge.Supports(pack)&&running&&game?.Id==pid){
                    State("Открываем мир для друга");
                    try{port=await WorldBridge.Open(game,ct);}
                    catch(IOException ex) when(!ct.IsCancellationRequested){
                        port=WorldPort.Find(pack.Folder,pid,gameStartedUtc);
                        if(port==0){State(ex.Message);throw;}
                    }

                }
                if(!running||game?.Id!=pid)throw new IOException();
                if(!WorldPort.Owned(pid,port))
                {
                    port=WorldPort.Find(pack.Folder,pid,gameStartedUtc);
                    if(port==0||!WorldPort.Owned(pid,port))
                    {
                        State("Мир закрылся или сменил порт. Открой его для сети и пригласи друга заново.");
                        throw new IOException();
                    }
                }
                State("Подключение к открытому миру");
                await socket.ConnectAsync(IPAddress.Loopback,port,ct);
                socket.NoDelay=true;
                State(pipe==rtc?"Напрямую · соединение установлено":"Резерв Supabase · соединение установлено");
                await CountTogether(bond,pipe,socket,life.Token);
            }else{
                listener!.Start(16);
                var localPort=((IPEndPoint)listener.LocalEndpoint).Port;
                if(running||Busy||!cfg.Packs.Contains(pack))throw new IOException();
                RunGame(pack,true,null,new Invite("127.0.0.1",localPort,pack.Version));
                pendingGuestPort=localPort;
                State("Ждём Minecraft. Если открылось меню, нажми «Напрямую» ещё раз для подсказки.");
                using var client=await pipe.AcceptGame(listener,ct);
                pendingGuestPort=0;listener.Stop();
                if(!running||playingPack!=pack.Id)throw new IOException();
                await pipe.ClientReady(ct);
                client.NoDelay=true;
                State(pipe==rtc?"Напрямую · соединение установлено":"Резерв Supabase · соединение установлено");
                await CountTogether(bond,pipe,client,life.Token);
            }
            DirectStatus("Связь завершена");
        }catch(Exception error){
            if(error is PeerLeftException)phase="Друг отключился до входа в мир. Повторите приглашение.";
            else if(phase=="Проверка UDP и NAT"&&error is OperationCanceledException)
                phase="Нет прямого маршрута. Отправьте новое приглашение «С резервом».";
            else if(error.Message==TogetherRelay.LimitMessage)phase=error.Message;
            else if(phase.StartsWith("Резерв Supabase ·")&&!life.IsCancellationRequested)
                phase="Резервный канал прервался. Откройте «Тест резерва» на обоих ПК и повторите приглашение.";
            else if(phase.StartsWith("Ждём Minecraft")&&error is OperationCanceledException)
                phase="Игра не подключилась за 8 минут. Проверь запуск сборки и запроси новое приглашение.";
            else if(phase.StartsWith("Ждём принятия"))phase="Приглашение истекло. Отправьте новое.";
            else if(phase.StartsWith("Ожидание ответа"))phase="Хозяин не ответил. Нужен новый пригласительный запрос.";
            DirectStatus(life.IsCancellationRequested?"Отключено":"Не удалось · "+phase+" / "+(error is SocketException se?se.SocketErrorCode.ToString():error.GetType().Name));
            if(!life.IsCancellationRequested&&IsLoaded&&!waitingClose){
                if(chatWindow==null&&running&&phase.Length>42&&popup==null)Notice("Игра с другом",phase);else if(chatWindow==null&&running)Toast("Напрямую",phase);
                else if(!running&&popup==null)Notice("Напрямую   /   "+phase,error is IOException&&phase.StartsWith("Проверка LAN")?error.Message:DirectHelp);
            }
        }finally{pendingGuestPort=0;directLife=null;}
    }
}
