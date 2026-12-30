using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LauncherLab;
public partial class MainWindow
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
    [StructLayout(LayoutKind.Sequential)] struct Bounds {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Bounds rect);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
    const int ChatKeyId=8108;
    static readonly string[] Shortcuts=["Shift + Tab","Ctrl + F8","F9","Выкл."];
    string Shortcut=>Shortcuts[Math.Clamp(cfg.ChatKey,0,3)];
    Window? chatWindow,gameToast;
    IntPtr gameHandle,chatHandle;
    HwndSource? hotSource;
    DispatcherTimer? gameTimer;
    int registered=-1;
    long toastUntil,checkAt,retryKey;
    Guid chatPeer;
    Guid? latestIncoming;
    bool initialSeen,loadingAlert;
    Action? refreshChat;
    int gameEpoch;
    bool ForegroundGame(){
        var h=GetForegroundWindow();
        GetWindowThreadProcessId(h,out var pid);
        if(h==IntPtr.Zero||!running||pid!=game!.Id)return false;
        gameHandle=h;return true;
    }
    void ReleaseKey(){
        if(registered>=0&&hotSource!=null)UnregisterHotKey(hotSource.Handle,ChatKeyId);
        registered=-1;
    }
    IntPtr GameKey(IntPtr hwnd,int message,IntPtr id,IntPtr data,ref bool handled){
        if(message==0x312&&id.ToInt32()==ChatKeyId){
            handled=true;
            if(chatWindow!=null)HideChat(true);
            else if(ForegroundGame()&&social?.Registered==true&&cfg.SocialEnabled)ShowChat(social);
        }
        return IntPtr.Zero;
    }
    void BeginGameChat(){
        if(inspect)return;
        StopGameChat();
        hotSource=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        hotSource?.AddHook(GameKey);
        gameTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
        gameTimer.Tick+=(_,_)=>GameTick();
        gameTimer.Start();
    }
    void StopGameChat(){
        gameEpoch++;gameTimer?.Stop();gameTimer=null;ReleaseKey();
        hotSource?.RemoveHook(GameKey);hotSource=null;
        HideChat(false);gameToast?.Close();gameToast=null;
        initialSeen=false;latestIncoming=null;chatPeer=Guid.Empty;
        gameHandle=IntPtr.Zero;retryKey=checkAt=0;
    }
    void GameTick(){
        var now=Environment.TickCount64;
        bool active=ForegroundGame();
        if(!active||now>=toastUntil)gameToast?.Hide();
        if(!running||social?.Registered!=true||!cfg.SocialEnabled||cfg.ChatKey is <0 or >2){
            ReleaseKey();HideChat(false);gameToast?.Hide();initialSeen=false;return;
        }
        bool inChat=chatWindow!=null&&chatHandle==GetForegroundWindow();
        if(!active&&!inChat){ReleaseKey();HideChat(false);return;}
        if(registered!=cfg.ChatKey&&hotSource!=null&&now>=retryKey){
            ReleaseKey();
            var (modifier,key)=cfg.ChatKey switch{1=>(2u,0x77u),2=>(0u,0x78u),_=>(4u,9u)};
            if(RegisterHotKey(hotSource.Handle,ChatKeyId,modifier|0x4000,key))registered=cfg.ChatKey;
            else{retryKey=now+30000;Toast("Клавиши заняты","Смени их в профиле друзей");}
        }
        if(now<checkAt)return;
        checkAt=now+2100;
        if(inChat)refreshChat?.Invoke();
        if(cfg.ChatAlerts&&cfg.FriendStatus!="Не беспокоить"&&!loadingAlert)CheckAlerts(social,gameEpoch);
    }
    sealed record Incoming(Guid id,Guid author,Guid bond,string? kind);
    async void CheckAlerts(Social api,int epoch){
        loadingAlert=true;
        var me=api.Me;
        try{
            var latest=(await api.Read<Incoming>("letters?select=id,author,bond,kind&author=neq."+me+"&order=sent.desc,id.desc&limit=1")).FirstOrDefault();
            if(epoch!=gameEpoch||api.Me!=me)return;
            bool fresh=initialSeen&&latest!=null&&latest.id!=latestIncoming;
            initialSeen=true;latestIncoming=latest?.id;
            if(!fresh||latest==null||!cfg.ChatAlerts||chatWindow!=null||!ForegroundGame())return;
            var player=(await api.Read<Social.Player>("players?id=eq."+latest.author)).FirstOrDefault();
            if(player==null||epoch!=gameEpoch||api.Me!=me||!ForegroundGame())return;
            chatPeer=latest.bond;
            Toast(player.login??"Друг",(latest.kind switch{"join"=>"Приглашение","pack"=>"Сборка",_=>"Сообщение"})+"   /   "+Shortcut);
        }catch{checkAt=Environment.TickCount64+5000;}
        finally{loadingAlert=false;}
    }
    void PositionGame(Window w,bool toast){
        if(gameHandle==IntPtr.Zero||!GetWindowRect(gameHandle,out var r)){w.WindowStartupLocation=WindowStartupLocation.CenterScreen;return;}
        var scale=Math.Max(1,GetDpiForWindow(gameHandle)/96d);
        w.Left=(toast?r.Right/scale-w.Width-22:(r.Left+r.Right)/2d/scale-w.Width/2);
        w.Top=toast?r.Top/scale+48:(r.Top+r.Bottom)/2d/scale-w.Height/2;
    }
    void Toast(string name,string label){
        var box=new StackPanel();box.Children.Add(Text(name,16,accent));box.Children.Add(Gap(Text(label),0,7));
        gameToast??=new Window{Width=350,Height=82,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowActivated=false,ShowInTaskbar=false,Focusable=false,IsHitTestVisible=false};
        gameToast.Content=Box(box,15);PositionGame(gameToast,true);gameToast.Show();toastUntil=Environment.TickCount64+3800;
    }
    void HideChat(bool restore){
        if(chatWindow==null)return;
        var old=chatWindow;chatWindow=null;refreshChat=null;chatHandle=IntPtr.Zero;old.Close();
        if(restore&&gameHandle!=IntPtr.Zero&&running){
            GetWindowThreadProcessId(gameHandle,out var pid);
            if(pid==game!.Id)SetForegroundWindow(gameHandle);
        }
    }
    void ShowChat(Social api){
        if(chatWindow!=null)return;
        gameToast?.Hide();
        var w=new Window{Width=870,Height=500,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowInTaskbar=false,Title="8to1 · Чат",Background=panel};
        chatWindow=w;PositionGame(w,false);
        w.Resources["Highlight"]=accent;
        w.Resources[typeof(Button)]=FindResource(typeof(Button));
        w.Closed+=(_,_)=>{if(chatWindow==w){chatWindow=null;chatHandle=IntPtr.Zero;refreshChat=null;}};
        w.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;HideChat(true);}};
        var root=new StackPanel{Margin=new Thickness(20)};
        var heading=Type("Друзья",24,accent);heading.Width=226;
        var name=Text("Загрузка…");name.Width=290;
        root.Children.Add(Line(heading,name,ActionButton("Группы",()=>{HideChat(false);WindowState=WindowState.Normal;Show();Activate();OpenGroups();}),Gap(ActionButton("К игре   /   Esc",()=>HideChat(true)),6)));
        var left=new StackPanel{Width=205};var right=new StackPanel{Width=600};
        root.Children.Add(Gap(Line(left,Gap(right,20)),0,15));
        var friends=List(left,232);var messages=List(right,313);
        var status=Text("Чат 8to1   /   "+Shortcut,16,muted);
        right.Children.Add(Gap(status,0,6));
        var input=Field("","Личное сообщение");input.Width=438;input.MaxLength=500;
        bool busy=false,sending=false;Guid shown=Guid.Empty;
        Social.Letter[] last=[];
        async void InvitePeer(){
            var pack=cfg.Packs.FirstOrDefault(x=>x.Id==playingPack);
            if(sending||shown!=chatPeer||chatPeer==Guid.Empty)return;
            if(pack==null||!HasSteam(pack)){status.Text="Steam недоступен для этой сборки.";return;}
            var bond=chatPeer;
            sending=true;
            try{
                CheckSteamPack(pack);
                status.Text="Открываем мир через Steam…";var address=await PublishSteam(pack);if(w!=chatWindow||bond!=chatPeer||api!=social)return;
                if(address==null){status.Text="Нет адреса Steam. Проверь мод и открой мир для сети.";return;}
                await api.Change("letters",new{bond,body="Steam P2P   /   "+SteamLabel(pack),kind="join",attachment=SteamPayload(pack,address)});
                status.Text="Приглашение отправлено";checkAt=0;Refresh();
            }catch(System.IO.IOException ex){status.Text=ex.Message;}
            catch{status.Text="Не удалось отправить приглашение.";}
            finally{sending=false;}
        }
        if(directState.Length>0)status.Text=directState;
        directDisplay=value=>status.Text=value;
        w.Closed+=(_,_)=>directDisplay=null;
        left.Children.Add(Gap(ActionButton(playingVersion=="1.12.2"?"Пригласить":"Напрямую",()=>{
            if(shown!=chatPeer||shown==Guid.Empty||sending)return;
            var bond=chatPeer;var friend=name.Text.Split("   /   ")[0];
            if(!cfg.Packs.Any(p=>p.Id==playingPack&&SteamPack(p))||directLife!=null){HideChat(false);WindowState=WindowState.Normal;Show();Activate();} DirectOffer(api,bond,friend);
        },true),0,6));
        if(cfg.Packs.Any(p=>p.Id==playingPack&&HasSteam(p)))left.Children.Add(Gap(ActionButton("Через Steam",InvitePeer),0,6));
        left.Children.Add(Gap(ActionButton("Связь / NAT",DirectInfo),0,6));
        async void Refresh(){
            if(busy||w!=chatWindow)return;
            busy=true;
            try{
                var view=await api.Snapshot(chatPeer);
                if(w!=chatWindow)return;
                var links=view.links.Where(x=>x.accepted&&x.blocked_by==null).OrderBy(x=>x.id).ToArray();
                var currentLink=links.FirstOrDefault(x=>x.id==chatPeer)??links.FirstOrDefault();
                chatPeer=currentLink?.id??Guid.Empty;
                if(shown!=chatPeer){last=[];messages.Children.Clear();input.Clear();shown=chatPeer;}
                friends.Children.Clear();
                foreach(var link in links){
                    var peer=link.sender==api.Me?link.recipient:link.sender;
                    var player=view.names.FirstOrDefault(x=>x.id==peer)?.login??"Друг";
                    var pulse=view.online.FirstOrDefault(x=>x.player==peer);
                    if(link.id==chatPeer)name.Text=player+"   /   "+(pulse?.activity is {Length:>0}?pulse.activity:pulse==null?"Не в сети":"В сети");
                    var label=new StackPanel{Width=166};
                    label.Children.Add(Text(player,16,link.id==chatPeer?accent:ink));
                    label.Children.Add(Gap(Text(pulse==null?"Не в сети":"В сети",16,pulse==null?(Light?C("555555"):C("B0B0B0")):muted),0,5));
                    var btn=ButtonFor(label,()=>{if(sending||link.id==chatPeer)return;chatPeer=link.id;input.Clear();messages.Children.Clear();input.IsEnabled=false;checkAt=0;Refresh();},player,link.id==chatPeer?surface:panel);
                    btn.Padding=new Thickness(8);friends.Children.Add(Gap(btn,0,0,0,5));
                }
                input.IsEnabled=chatPeer!=Guid.Empty&&!sending;
                if(currentLink==null){name.Text="Добавь друзей в лаунчере";messages.Children.Clear();return;}
                var target=chatPeer;
                if(view.latest!=last.FirstOrDefault()?.id||messages.Children.Count==0){
                    var rows=await api.Read<Social.Letter>("letters?select=id,author,body,sent,project,kind&bond=eq."+target+"&order=sent.desc,id.desc&limit=40");
                    if(w!=chatWindow||target!=chatPeer)return;
                    var scroll=(ScrollViewer)messages.Parent;
                    bool bottom=last.Length==0||scroll.ScrollableHeight-scroll.VerticalOffset<30||rows.FirstOrDefault()?.author==api.Me;
                    last=rows;messages.Children.Clear();
                    if(rows.Length==0)messages.Children.Add(Explain("Напиши первое сообщение."));
                    foreach(var msg in rows.Reverse()){
                        var mine=msg.author==api.Me;
                        var bubble=new StackPanel{MaxWidth=440};
                        bubble.Children.Add(Text((mine?"Ты":"Друг")+"   "+msg.sent.ToLocalTime().ToString("HH:mm"),16,mine?accent:muted));
                        bubble.Children.Add(Gap(Explain(ReadCard(msg.body) is {} foxCard ? foxCard.Caption+"   /   Открой в лаунчере" : msg.body,ink),0,6));
                        if(msg.kind=="join")bubble.Children.Add(Gap(ActionButton(mine?(msg.body.StartsWith("Напрямую")?"Связь":"Скопировать адрес"):msg.body.StartsWith("Steam P2P   /   ",StringComparison.Ordinal)?SteamAccept:"Принять",async ()=>{
                            try{
                                var parts=(await api.Read<Attachment>("letters?select=attachment&id=eq."+msg.id)).Single().attachment.Split('\n');
                                if(w!=chatWindow||chatPeer!=target)return;
                                if(parts[0]==DirectPrefix){
                                    if(mine){DirectInfo();return;}
                                    HideChat(false);WindowState=WindowState.Normal;Show();Activate();
                                    DirectAccept(string.Join("\n",parts),msg,target);return;
                                }
                                if(!mine){HideChat(false);WindowState=WindowState.Normal;Show();Activate();JoinDialog(string.Join("\n",parts),msg.body.StartsWith("Steam P2P   /   ",StringComparison.Ordinal));return;}
                                Clipboard.SetText(Invite.Parse(parts[0],parts[1]).Address);status.Text="Адрес скопирован для сетевой игры.";
                            }catch{status.Text="Адрес недоступен.";}
                        }),0,6));
                        if(msg.kind=="pack")bubble.Children.Add(Explain("Сборку можно установить после выхода из игры."));
                        var tile=Box(bubble,11);tile.Background=surface;tile.HorizontalAlignment=mine?HorizontalAlignment.Right:HorizontalAlignment.Left;
                        messages.Children.Add(Gap(tile,0,0,12,8));
                    }
                    if(bottom)scroll.ScrollToEnd();
                }
                if(status.Text.StartsWith("Нет связи"))status.Text="Чат 8to1   /   "+Shortcut;
            }catch{status.Text="Нет связи. Повторяем…";}
            finally{busy=false;}
        }
        async void Send(){
            if(sending||!input.IsEnabled||chatPeer==Guid.Empty||shown!=chatPeer||string.IsNullOrWhiteSpace(input.Text))return;
            sending=true;input.IsEnabled=false;
            try{
                await api.Change("letters",new{bond=chatPeer,body=input.Text.Trim()});
                input.Clear();status.Text="Отправлено";checkAt=0;Refresh();
            }catch{status.Text="Не отправлено. Повтори попытку.";}
            finally{sending=false;input.IsEnabled=true;if(w==chatWindow)input.Focus();}
        }
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Send();}};
        right.Children.Add(Gap(Line(input,Gap(ActionButton("Отправить",Send,true),8)),0,8));
        w.Content=new Viewbox{Child=root,Stretch=Stretch.Uniform};
        root.Width=830;root.Height=460;
        refreshChat=Refresh;
#if INSPECT
        if(inspect){w.ShowActivated=false;w.Topmost=false;w.Left=-9000;w.Top=-9000;}
#endif
        w.Show();chatHandle=new WindowInteropHelper(w).Handle;if(!inspect)w.Activate();Refresh();input.Focus();
    }
}