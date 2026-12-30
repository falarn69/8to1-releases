using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Net.Http;
using System.Windows.Input;

namespace LauncherLab;
public partial class MainWindow
{
    Social? social;
    Guid selectedFriend;
    bool socialBusy,connected;
    DateTime nextPulse;
    Action? refreshFriends;
    void InitSocial()
    {
        try{social=new(Social.Production,System.IO.Path.GetDirectoryName(file)!);}
        catch{ return; }
        if(!social.Registered)cfg.SocialEnabled=false;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        timer.Tick+=(_,_)=>{
            if(!cfg.SocialEnabled||closingFriends||!social.Registered)return;
            if(DateTime.UtcNow>=nextPulse)SignalPresence();
            if(current==13&&!socialBusy)refreshFriends?.Invoke();
        };
        Closing+=async (_,e)=>{
            if(e.Cancel||closingFriends||!cfg.SocialEnabled||!social.Registered||inspect)return;
            e.Cancel=true;closingFriends=true;timer.Stop();IsEnabled=false;
            await Task.Yield();
            try{await ClearPresence().WaitAsync(TimeSpan.FromSeconds(2));}catch{}
            Close();
        };
        Closed+=(_,_)=>{timer.Stop();social.Dispose();};

#if INSPECT
        if(inspect&&Environment.GetCommandLineArgs().Contains("--live102"))timer.Start();
#endif
        if(!inspect){timer.Start();Loaded+=(_,_)=>SignalPresence();}
    }
    bool closingFriends;
    string? playingVersion,playingPack;
    readonly SemaphoreSlim pulseGate=new(1,1);
    async Task ClearPresence(){
        await pulseGate.WaitAsync();
        try{await social!.Hide();}finally{pulseGate.Release();}
    }
    async void SignalPresence(){
        if(!cfg.SocialEnabled||social?.Registered!=true||closingFriends)return;
        nextPulse=DateTime.UtcNow.AddSeconds(12);
        try{await Heartbeat();}catch{nextPulse=DateTime.UtcNow.AddSeconds(4);}
    }
    async Task Heartbeat(){
        await pulseGate.WaitAsync();
        try{
            if(!cfg.SocialEnabled||social==null||!social.Registered||closingFriends)return;
            if(!connected){await social.Sync();connected=true;}
            if(cfg.FriendStatus=="Невидимка"){await social.Hide();nextPulse=DateTime.UtcNow.AddSeconds(60);return;}
            await social.Ping(cfg.FriendStatus!=""?cfg.FriendStatus:cfg.ShareActivity&&playingVersion!=null?"В игре "+playingVersion:"");
            nextPulse=DateTime.UtcNow.AddSeconds(12);
        }finally{pulseGate.Release();}
    }
    async void SocialWork(Func<Task> work,bool quiet=false)
    {
        if(socialBusy){if(!quiet)Notify("Друзья","Идёт обновление. Попробуй через секунду.");return;}
        socialBusy=true;
        try{await work();}
        catch(Exception ex){

            if(!quiet)Notify("Друзья",ex is System.IO.IOException or System.IO.InvalidDataException or InvalidOperationException?ex.Message:"Не удалось подключиться. Проверь интернет.",true);
        }
        finally{socialBusy=false;}
    }
    void Friends()
    {
        refreshFriends=null;
        if(social is not {} api){Screen("Друзья").Children.Add(Explain("Не удалось открыть сохранённый профиль Windows. Файл оставлен без изменений."));return;}
        int page=generation;
        bool Here()=>generation==page&&current==13;
        if(!api.Registered){
            FriendsLogin(api,page);return;
        }
        if(!cfg.SocialEnabled){cfg.SocialEnabled=true;Save();}
        if(showGroups){showGroups=false;GroupPage(api);return;}
        Social.Player[] names=[];
        string Code(Guid id)=>names.FirstOrDefault(x=>x.id==id)?.friend_code?.Insert(5,"-")??"…";
        void CopyCode(){
            var value=Code(api.Me);
            if(value=="…"){Notify("Друзья","Загружаем код. Попробуй ещё раз.");return;}
            var d=Dialog("Мой код",470);
            d.Children.Add(Gap(Type(value,40,accent),0,12));
            d.Children.Add(Gap(Explain("Передай код другу для отправки заявки."),0,14));
            d.Children.Add(Gap(Line(ActionButton("Скопировать",()=>{
                try{Clipboard.SetText(value);Dismiss();Notify("Код скопирован",value);}
                catch{Notify("Код",value);}
            },true),Gap(ActionButton("Закрыть",Dismiss),8)),0,20));
        }
        void SettingsDialog(){
            var d=Dialog("Профиль друзей");
            d.Children.Add(ActionButton("Статус   /   "+(cfg.FriendStatus==""?"Авто":cfg.FriendStatus),()=>{
                var choose=Dialog("Статус");
                foreach(var value in new[]{"","Ищу компанию","Можно присоединиться","Не беспокоить","Невидимка"})
                    choose.Children.Add(Gap(ActionButton(value==""?"Авто":value,()=>{cfg.FriendStatus=value;Save();SignalPresence();Dismiss();Go(13);},value==cfg.FriendStatus),0,6));
                choose.Children.Add(Gap(ActionButton("Назад",SettingsDialog),0,12));
            }));
            d.Children.Add(Text(api.Login+"   /   "+Code(api.Me)));
            d.Children.Add(Gap(Explain("Друзьям виден твой статус в сети. Можно также показывать версию запущенной игры. Игровые ники здесь не отображаются."),0,18));
            d.Children.Add(Gap(ActionButton("Показывать игру     "+(cfg.ShareActivity?"Да":"Нет"),()=>{
                cfg.ShareActivity=!cfg.ShareActivity;Save();SignalPresence();Go(13);
            }),0,14));
            d.Children.Add(Gap(Explain("Чат в игре   /   Оконный режим или без рамки. Esc возвращает в игру."),0,16));
            d.Children.Add(Gap(Line(ActionButton("Клавиши   "+Shortcut,()=>{cfg.ChatKey=(cfg.ChatKey+1)%4;retryKey=0;Save();SettingsDialog();}),Gap(ActionButton("Уведомления   "+(cfg.ChatAlerts?"Да":"Нет"),()=>{cfg.ChatAlerts=!cfg.ChatAlerts;Save();SettingsDialog();}),8)),0,10));
            d.Children.Add(Gap(Explain("После выхода для входа понадобятся логин и пароль. Друзья и переписка сохранятся."),0,20));
            d.Children.Add(Gap(Line(ActionButton("Выйти",()=>SocialWork(async()=>{
                await pulseGate.WaitAsync();try{await api.SignOut();}finally{pulseGate.Release();}
                directLife?.Cancel();cfg.SocialEnabled=false;Save();connected=false;selectedFriend=default;nextPulse=DateTime.MinValue;
                if(Here())Go(13);
            })),Gap(ActionButton("Готово",Dismiss,true),10)),0,16));
        }
        void Add(){
            var d=Dialog("Добавить друга");
            d.Children.Add(Explain("Попроси друга нажать «Мой код» и вставь сюда его код."));
            var code=Field("","Код друга");code.MaxLength=40;
            d.Children.Add(Gap(code,0,16));code.Focus();
            var error=Text("",16,accent);d.Children.Add(Gap(error,0,8));
            void Invite(){
                var key=code.Text.Trim().Replace("-","").Replace(" ","").ToUpperInvariant();
                bool shortCode=key.Length==10&&key.All(Uri.IsHexDigit);
                Guid id=default;
                if(!shortCode&&(!Guid.TryParse(code.Text.Trim(),out id)||id==Guid.Empty||id==api.Me)){error.Text="Введи код другого игрока.";return;}
                SocialWork(async()=>{
                    if(shortCode)await api.Change("rpc/invite_code",new{code=key});
                    else await api.Change("bonds",new{recipient=id});
                    if(Here()){selectedFriend=default;Go(13);Notify("Заявка отправлена","Ожидаем ответа друга.");}
                });
            }
            code.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Invite();};
            d.Children.Add(Gap(Line(ActionButton("Отправить заявку",Invite,true),Gap(ActionButton("Отмена",Dismiss),8)),0,16));
        }
        var groups=ActionButton("Группы",OpenGroups,true);
        long nextGroupCheck=0;
        var root=Screen("Друзья",Line(groups,Gap(ActionButton("Мой код",CopyCode),8),Gap(ActionButton("Профиль",SettingsDialog),8),Gap(ActionButton("+ Добавить",Add,true),8)));
        var side=new StackPanel{Width=306};
        var chat=new StackPanel{Width=652};
        root.Children.Add(Line(Box(side,20),Gap(Box(chat,20),14)));
        var state=Text("Подключаемся...",16,muted);side.Children.Add(state);
        var search=Field("","Поиск по друзьям");
        side.Children.Add(Gap(search,0,8));
        var people=List(side,328);
        var head=new StackPanel{Height=57};chat.Children.Add(head);
        var messages=List(chat,289);
        var editor=new StackPanel{Height=53};chat.Children.Add(editor);
        Social.Bond[] links=[];Social.Pulse[] pulses=[];
        Social.Letter[] last=[];
        bool polling=false;long revision=0;bool disconnected=false;
        Guid Peer(Social.Bond b)=>b.sender==api.Me?b.recipient:b.sender;
        string Name(Social.Bond b)=>names.FirstOrDefault(x=>x.id==Peer(b))?.login??"Гость "+Peer(b).ToString("N")[..6];
        string Status(Social.Bond b){
            if(b.blocked_by!=null)return "Заблокирован";
            if(!b.accepted)return b.sender==api.Me?"Заявка отправлена":"Входящая заявка";
            if(disconnected)return "Статус неизвестен";
            var p=pulses.FirstOrDefault(x=>x.player==Peer(b));
            return p==null?"Не в сети":string.IsNullOrWhiteSpace(p.activity)?"В сети":p.activity;
        }
        void Modify(Social.Bond b,string action){
            SocialWork(async()=>{
                var path="bonds?id=eq."+b.id;
                if(action=="accept")await api.Change(path,new{accepted=true},HttpMethod.Patch);
                else if(action=="block")await api.Change(path,new{blocked_by=api.Me},HttpMethod.Patch);
                else await api.Change(path,null,HttpMethod.Delete);
                if(Here())Go(13);
            });
        }
        void ManageFriend(Social.Bond b){
            var d=Dialog(Name(b),740);
            long seconds=cfg.TogetherSeconds.GetValueOrDefault(b.id.ToString());
            d.Children.Add(Explain("Время вместе через 8to1 на этом ПК   /   "+(seconds/3600)+" ч "+(seconds/60%60)+" мин",accent));
            if(seconds>=3600)d.Children.Add(Explain(seconds>=360000?"Достижение   /   Сто часов вместе":"Достижение   /   Первый час вместе"));
            d.Children.Add(Gap(Line(ActionButton("Снимок",()=>ChooseShot(data=>SocialWork(async()=>{
                await api.Change("letters",new{bond=b.id,kind="photo",body="Снимок Minecraft",attachment=data});Dismiss();refreshFriends?.Invoke();
            }))),Gap(ActionButton("Подарок",()=>FoxGift(i=>SocialWork(async()=>{
                await api.Change("letters",new{bond=b.id,kind="gift",body="Лисья почта   /   "+things[i],attachment=i.ToString()});Dismiss();refreshFriends?.Invoke();
            }))),8),Gap(ActionButton("Играть",()=>PlayTogether()),8)),0,12,0,12));
            d.Children.Add(Gap(Line(ActionButton("Лисья почта",()=>FoxLetter(api,b,Name(b))),
                Gap(ActionButton("Достижения",()=>DuoPanel(Name(b),seconds)),8),
                Gap(ActionButton("Моя карточка",()=>EditPlayerCard(text=>SocialWork(async()=>{
                    await api.Change("letters",new{bond=b.id,body=text});Dismiss();refreshFriends?.Invoke();
                }),seconds)),8)),0,0,0,12));
            d.Children.Add(Text("Код   "+Code(Peer(b))));d.Children.Add(Gap(Explain(Status(b),accent),0,8));
            d.Children.Add(Gap(Explain("При удалении переписка исчезнет у обоих. Блокировка скроет чат и запретит новые заявки до разблокировки."),0,14));
            d.Children.Add(Gap(Line(ActionButton("Удалить",()=>Modify(b,"delete")),Gap(ActionButton("Заблокировать",()=>Modify(b,"block")),8),Gap(ActionButton("Назад",Dismiss),8)),0,18));
        }
        async Task Letters(Social.Bond b){
            var stamp=++revision;var path="letters?select=id,author,body,sent,project,kind&bond=eq."+b.id+"&order=sent.desc,id.desc"; 
            var rows=await api.Read<Social.Letter>(path+"&limit=50");
            if(stamp!=revision||!Here()||selectedFriend!=b.id||rows.SequenceEqual(last)&&messages.Children.Count>0)return;
            var scroll=(ScrollViewer)messages.Parent;
            bool bottom=last.Length==0||scroll.ScrollableHeight-scroll.VerticalOffset<25||rows.FirstOrDefault()?.author==api.Me;
            last=rows;messages.Children.Clear();
            if(rows.Length==0)messages.Children.Add(Explain("Поздоровайся или предложи сборку. Здесь будут последние 50 сообщений."));
            foreach(var m in rows.Reverse()){
                bool own=m.author==api.Me;
                var bubble=new StackPanel{MaxWidth=480};
                bubble.Children.Add(Text((own?api.Login!:Name(b))+"   "+m.sent.ToLocalTime().ToString("HH:mm"),16,own?accent:muted));
                if(m.kind==null&&ReadPlayerCard(m.body) is {} playerCard)
                    bubble.Children.Add(Gap(ActionButton("Профиль игрока",()=>PlayerPanel(own?api.Login!:Name(b),playerCard)),0,6));
                else if(m.kind==null && ReadCard(m.body) is {} cardData){
                    if(!own && cardData.Joined && cfg.Fox.JourneyEnd>0 && cardData.End==cfg.Fox.JourneyEnd &&
                        cardData.Route==cfg.Fox.JourneyRoute && cfg.Fox.JourneyCompanion==""){
                        cfg.Fox.JourneyCompanion=Name(b);Save();
                    }
                    bubble.Children.Add(Gap(Explain(cardData.Caption,ink),0,4));
                    bubble.Children.Add(Gap(ActionButton("Открыть открытку",()=>ViewFoxCard(api,b,Name(b),cardData,own)),0,6));
                }else bubble.Children.Add(Gap(Explain(m.body,ink),0,4));
                if(m.kind is "photo" or "gift")bubble.Children.Add(Gap(ActionButton(m.kind=="photo"?(m.body==VoiceTitle?"Слушать":"Открыть снимок"):"Посмотреть подарок",()=>SocialWork(()=>AttachmentDialog(api,m))),0,6));
                if(m.kind is "pack" or "join")bubble.Children.Add(Gap(ActionButton(m.kind=="join"?InviteCaption(m.body,own):"Открыть сборку",()=>SocialWork(()=>AttachmentDialog(api,m)),true),0,6));
                if(m.project is {Length:8} project)bubble.Children.Add(Gap(ActionButton("Смотреть в Modrinth",()=>BrowsePacks(project,m.body)),0,6));
                var card=Box(bubble,10);card.Background=surface;card.HorizontalAlignment=own?HorizontalAlignment.Right:HorizontalAlignment.Left;
                messages.Children.Add(Gap(card,0,0,12,8));
            }
            if(bottom)scroll.ScrollToEnd();
        }
        void Compose(Social.Bond b){
            var input=Field("","Сообщение");input.Width=188;input.MaxLength=500;
            void Send(string body,string? project=null){
                if(string.IsNullOrWhiteSpace(body))return;
                SocialWork(async()=>{
                    await api.Change("letters",new{bond=b.id,body=body.Trim(),project});
                    if(!Here()||selectedFriend!=b.id)return;
                    if(project!=null)Dismiss();else if(input.Text==body)input.Clear();
                    await Letters(b);
                });
            }
            async Task Deliver(string body,string kind,string attachment){
                await api.Change("letters",new{bond=b.id,body,kind,attachment});
                if(!Here()||selectedFriend!=b.id)return;
                Dismiss();await Letters(b);
            }
            void Share(){
                var d=Dialog("Поделиться сборкой");
                d.Children.Add(Explain("Друг получит версии игры, загрузчика и ссылки на установленные моды, шейдеры и ресурспаки из каталога. Без миров, настроек и отключённых модов."));
                var list=List(d,232);
                foreach(var pack in cfg.Packs.Where(p=>!p.Standalone)){
                    list.Children.Add(Gap(ActionButton(pack.Name+"   /   "+pack.Version+"   /   "+Loader(pack),()=>SocialWork(async()=>{
                        var owner=popup;var data=await Task.Run(()=>Manifest(pack));
                        if(Here()&&selectedFriend==b.id&&popup==owner&&owner!=null)await Deliver("Сборка   /   "+pack.Name+"   /   "+pack.Version,"pack",data);
                    }),true),0,8));
                    if(pack.ModrinthProject is {Length:8} project)
                        list.Children.Add(Gap(ActionButton("Ссылка на проект Modrinth",()=>Send(pack.Name,project)),0,5));
                }
                if(list.Children.Count==0)list.Children.Add(Gap(Explain("Создай сборку в разделе «Мои сборки».",ink),0,20));
                d.Children.Add(ActionButton("Назад",Dismiss));
            }            input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Send(input.Text);}};
            editor.Children.Add(Gap(Line(input,Gap(ActionButton("Голос",()=>VoicePanel(Name(b),data=>SocialWork(()=>Deliver(VoiceTitle,"photo",data)))),6),Gap(ActionButton("Игра",()=>InviteFriend((body,kind,data)=>SocialWork(()=>Deliver(body,kind,data)),Name(b))),6),Gap(ActionButton("Сборка",Share),8),Gap(ActionButton("Отправить",()=>Send(input.Text),true),8)),0,8));
        }
        void Draw(bool reset){
            people.Children.Clear();head.Children.Clear();
            if(reset){last=[];messages.Children.Clear();editor.Children.Clear();}
            foreach(var item in links.Where(x=>Name(x).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))){
                var label=new StackPanel{Width=246};
                label.Children.Add(Text(Name(item)));
                var status=Status(item);
                var color=status=="Не в сети" ? C(Light?"555555":"B0B0B0") : item.id==selectedFriend?accent:muted;
                label.Children.Add(Gap(Text(status,16,color),0,5));
                var button=ButtonFor(label,()=>{
                    if(item.id==selectedFriend)return;
                    selectedFriend=item.id;Draw(true);
                    refreshFriends?.Invoke();
                },Name(item),item.id==selectedFriend?surface:panel);
                button.Padding=new Thickness(10);people.Children.Add(Gap(button,0,5));
            }
            var b=links.FirstOrDefault(l=>l.id==selectedFriend);
            if(b==null){
                head.Children.Add(Type("Здесь будет ваш чат",24));
                if(reset)messages.Children.Add(Explain("Нажми «Мой код», чтобы увидеть код и передать его другу. Если у тебя уже есть код друга, нажми «+ Добавить»."));
                return;
            }
            var title=Type(Name(b),24);title.Width=330;
            if(b.blocked_by!=null){head.Children.Add(Line(title,ActionButton("Разблокировать",()=>Modify(b,"delete"))));return;}
            if(!b.accepted){
                head.Children.Add(title);
                if(!reset)return;
                messages.Children.Add(Text("Код   "+Code(Peer(b)),16,muted));
                bool incoming=b.recipient==api.Me;
                var actions=Line();
                if(incoming)actions.Children.Add(ActionButton("Принять",()=>Modify(b,"accept"),true));
                actions.Children.Add(Gap(ActionButton(incoming?"Отклонить":"Отменить заявку",()=>Modify(b,"delete")),incoming?8:0));
                if(incoming)actions.Children.Add(Gap(ActionButton("Заблокировать",()=>Modify(b,"block")),8));
                messages.Children.Add(Gap(actions,0,16));return;
            }
            head.Children.Add(Line(title,ActionButton("Профиль и подарки",()=>ManageFriend(b))));
            if(reset)Compose(b);
        }
        async void Update(){
            if(!Here()||polling||!api.Registered||closingFriends)return;
            polling=true;
            var focus=selectedFriend;var stamp=revision;
            try{
                if(Environment.TickCount64>=nextGroupCheck){
                    nextGroupCheck=Environment.TickCount64+12000;
                    try{
                        var counts=await api.Change("rpc/groups12",new{op="index"});
                        var count=counts.EnumerateArray().Count(x=>x.GetProperty("unread").GetBoolean()||x.GetProperty("role").GetString()=="invite");
                        groups.Content=Text(count==0?"Группы":"Группы  +"+count,15,onAccent,true);
                    }catch{}
                }
                var view=await api.Snapshot(focus);
                if(!Here()||revision!=stamp)return;
                var old=links.FirstOrDefault(b=>b.id==selectedFriend);
                var changed=disconnected||!view.names.SequenceEqual(names)||!view.online.SequenceEqual(pulses);disconnected=false;
                names=view.names;pulses=view.online;
                var sorted=view.links.OrderBy(x=>x.blocked_by!=null?3:x.accepted?1:x.recipient==api.Me?0:2).ThenBy(Name).ThenBy(x=>x.id).ToArray();
                changed|=!sorted.SequenceEqual(links);links=sorted;
                var active=links.FirstOrDefault(b=>b.id==selectedFriend)??links.FirstOrDefault();
                selectedFriend=active?.id??default;
                bool reset=old!=active||head.Children.Count==0;
                if(reset||changed)Draw(reset);
                if(active!=null&&active.accepted&&active.blocked_by==null&&(focus!=active.id||messages.Children.Count==0||view.latest!=last.FirstOrDefault()?.id))
                    await Letters(active);
                state.Text="Друзья   "+links.Count(x=>x.accepted&&x.blocked_by==null)+"     Заявки   "+links.Count(x=>!x.accepted&&x.blocked_by==null);
            }catch{state.Text="Нет связи. Повторяем...";disconnected=true;pulses=[];if(Here())Draw(false);}
            finally{polling=false;}
        }
        search.TextChanged+=(_,_)=>Draw(false);
        refreshFriends=Update;
        if(DateTime.UtcNow>=nextPulse)SignalPresence();
        Update();
    }
}
