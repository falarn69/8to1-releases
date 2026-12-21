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
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
        timer.Tick+=(_,_)=>{
            if(!cfg.SocialEnabled||socialBusy)return;
            if(current==13&&popup==null&&refreshFriends!=null)refreshFriends.Invoke();
            else if(DateTime.UtcNow>=nextPulse)SocialWork(Heartbeat,true);
        };
        Closed+=(_,_)=>{timer.Stop();social.Dispose();};
        if(!inspect)timer.Start();
    }

    async Task Heartbeat()
    {
        if(!cfg.SocialEnabled||social==null||!social.Registered)return;
        if(!connected){await social.Sync();connected=true;}
        await social.Ping(cfg.ShareActivity&&running?"В игре "+ActivePack?.Version:"");
        nextPulse=DateTime.UtcNow.AddSeconds(55);
    }
    async void SocialWork(Func<Task> work,bool quiet=false)
    {
        if(socialBusy){if(!quiet)Notify("Друзья","Идёт обновление. Попробуй через секунду.");return;}
        socialBusy=true;
        try{await work();}
        catch(Exception ex){
            nextPulse=DateTime.UtcNow.AddSeconds(30);
            if(!quiet)Notify("Друзья",ex is System.IO.IOException?ex.Message:"Не удалось подключиться. Проверь интернет.",true);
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
            d.Children.Add(Text(api.Login+"   /   "+Code(api.Me)));
            d.Children.Add(Gap(Explain("Друзьям виден твой статус в сети. Можно также показывать версию запущенной игры. Игровые ники здесь не отображаются."),0,18));
            d.Children.Add(Gap(ActionButton("Показывать игру     "+(cfg.ShareActivity?"Да":"Нет"),()=>{
                cfg.ShareActivity=!cfg.ShareActivity;Save();nextPulse=DateTime.MinValue;SettingsDialog();if(!socialBusy)SocialWork(Heartbeat);
            }),0,14));
            d.Children.Add(Gap(Explain("После выхода для входа понадобятся логин и пароль. Друзья и переписка сохранятся."),0,20));
            d.Children.Add(Gap(Line(ActionButton("Выйти",()=>SocialWork(async()=>{
                await api.SignOut();
                cfg.SocialEnabled=false;Save();connected=false;selectedFriend=default;nextPulse=DateTime.MinValue;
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
                    if(Here()){Go(13);Notify("Заявка отправлена","Ожидаем ответа друга.");}
                });
            }
            code.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Invite();};
            d.Children.Add(Gap(Line(ActionButton("Отправить заявку",Invite,true),Gap(ActionButton("Отмена",Dismiss),8)),0,16));
        }
        var root=Screen("Друзья",Line(ActionButton("Мой код",CopyCode),Gap(ActionButton("Профиль",SettingsDialog),8),Gap(ActionButton("+ Добавить",Add,true),8)));
        var side=new StackPanel{Width=306};
        var chat=new StackPanel{Width=652};
        root.Children.Add(Line(Box(side,20),Gap(Box(chat,20),14)));
        var state=Text("Подключаемся...",16,muted);side.Children.Add(state);
        var people=List(side,383);
        var head=new StackPanel{Height=57};chat.Children.Add(head);
        var messages=List(chat,289);
        var editor=new StackPanel{Height=53};chat.Children.Add(editor);
        Social.Bond[] links=[];Social.Pulse[] pulses=[];
        Social.Letter[] last=[];
        DateTime nextList=DateTime.MinValue;
        Guid Peer(Social.Bond b)=>b.sender==api.Me?b.recipient:b.sender;
        string Name(Social.Bond b)=>names.FirstOrDefault(x=>x.id==Peer(b))?.login??"Гость "+Peer(b).ToString("N")[..6];
        string Status(Social.Bond b){
            if(b.blocked_by!=null)return "Заблокирован";
            if(!b.accepted)return b.sender==api.Me?"Заявка отправлена":"Входящая заявка";
            var p=pulses.FirstOrDefault(x=>x.player==Peer(b));
            return p==null||DateTimeOffset.UtcNow-p.seen>TimeSpan.FromMinutes(2)?"Не в сети":string.IsNullOrWhiteSpace(p.activity)?"В сети":p.activity;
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
            var d=Dialog(Name(b));
            d.Children.Add(Text("Код   "+Code(Peer(b))));
            d.Children.Add(Gap(Explain("При удалении переписка исчезнет у обоих. Блокировка скроет чат и запретит новые заявки до разблокировки."),0,14));
            d.Children.Add(Gap(Line(ActionButton("Удалить",()=>Modify(b,"delete")),Gap(ActionButton("Заблокировать",()=>Modify(b,"block")),8),Gap(ActionButton("Назад",Dismiss),8)),0,18));
        }
        async Task Letters(Social.Bond b){
            var path="letters?bond=eq."+b.id+"&order=sent.desc"; 
            if(last.Length>0){
                var newest=await api.Read<Social.Letter>(path+"&limit=1");
                if(newest.FirstOrDefault()==last.FirstOrDefault())return;
            }
            var rows=await api.Read<Social.Letter>(path+"&limit=50");
            if(!Here()||selectedFriend!=b.id||rows.SequenceEqual(last)&&messages.Children.Count>0)return;
            var scroll=(ScrollViewer)messages.Parent;
            bool bottom=last.Length==0||scroll.ScrollableHeight-scroll.VerticalOffset<25||rows.FirstOrDefault()?.author==api.Me;
            last=rows;messages.Children.Clear();
            if(rows.Length==0)messages.Children.Add(Explain("Поздоровайся или предложи сборку. Здесь будут последние 50 сообщений."));
            foreach(var m in rows.Reverse()){
                bool own=m.author==api.Me;
                var bubble=new StackPanel{MaxWidth=480};
                bubble.Children.Add(Text((own?api.Login!:Name(b))+"   "+m.sent.ToLocalTime().ToString("HH:mm"),16,own?accent:muted));
                bubble.Children.Add(Gap(Explain(m.body,ink),0,4));
                if(m.project is {Length:8} project)bubble.Children.Add(Gap(ActionButton("Смотреть в Modrinth",()=>BrowsePacks(project,m.body)),0,6));
                var card=Box(bubble,10);card.Background=surface;card.HorizontalAlignment=own?HorizontalAlignment.Right:HorizontalAlignment.Left;
                messages.Children.Add(Gap(card,0,0,12,8));
            }
            if(bottom)scroll.ScrollToEnd();
        }
        void Compose(Social.Bond b){
            var input=Field("","Сообщение");input.Width=366;input.MaxLength=500;
            void Send(string body,string? project=null){
                if(string.IsNullOrWhiteSpace(body))return;
                SocialWork(async()=>{
                    await api.Change("letters",new{bond=b.id,body=body.Trim(),project});
                    if(!Here()||selectedFriend!=b.id)return;
                    if(project!=null)Dismiss();else if(input.Text==body)input.Clear();
                    await Letters(b);
                });
            }
            void Share(){
                var d=Dialog("Поделиться сборкой");
                d.Children.Add(Explain("Друг получит ссылку на проект Modrinth. Личные файлы и изменения сборки останутся на компьютере."));
                var list=List(d,232);
                foreach(var pack in cfg.Packs.Where(p=>p.ModrinthProject is {Length:8}&&!p.Standalone))
                    list.Children.Add(Gap(ActionButton(pack.Name,()=>Send(pack.Name,pack.ModrinthProject)),0,8));
                if(list.Children.Count==0)list.Children.Add(Gap(Explain("Сначала установи сборку из каталога Modrinth.",ink),0,20));
                d.Children.Add(ActionButton("Назад",Dismiss));
            }
            input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Send(input.Text);}};
            editor.Children.Add(Gap(Line(input,Gap(ActionButton("Сборка",Share),8),Gap(ActionButton("Отправить",()=>Send(input.Text),true),8)),0,8));
        }
        void Draw(bool reset){
            people.Children.Clear();head.Children.Clear();
            if(reset){last=[];messages.Children.Clear();editor.Children.Clear();}
            foreach(var item in links){
                var label=new StackPanel{Width=246};
                label.Children.Add(Text(Name(item)));label.Children.Add(Gap(Text(Status(item),16,item.id==selectedFriend?accent:muted),0,5));
                var button=ButtonFor(label,()=>{
                    if(item.id==selectedFriend)return;
                    selectedFriend=item.id;Draw(true);
                    if(item.accepted&&item.blocked_by==null&&!socialBusy)SocialWork(()=>Letters(item));
                },Name(item),item.id==selectedFriend?surface:panel);
                button.Padding=new Thickness(10);people.Children.Add(Gap(button,0,5));
            }
            var b=links.FirstOrDefault(l=>l.id==selectedFriend);
            if(b==null){
                head.Children.Add(Type("Здесь будет ваш чат",24));
                if(reset)messages.Children.Add(Explain("Нажми «Мой код», чтобы увидеть код и передать его другу. Если у тебя уже есть код друга, нажми «+ Добавить»."));
                return;
            }
            var title=Type(Name(b),24);title.Width=370;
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
            head.Children.Add(Line(title,ActionButton("Управление",()=>ManageFriend(b))));
            if(reset)Compose(b);
        }
        async Task Update(){
            try{
                if(DateTime.UtcNow>=nextPulse)await Heartbeat();
                if(DateTime.UtcNow>=nextList){
                    var rows=await api.Read<Social.Bond>("bonds");
                    names=await api.Read<Social.Player>("players");pulses=await api.Read<Social.Pulse>("pulses");
                    if(!Here())return;
                    var old=links.FirstOrDefault(b=>b.id==selectedFriend);
                    links=rows.OrderBy(x=>x.blocked_by!=null?3:x.accepted?1:x.recipient==api.Me?0:2).ThenBy(Name).ToArray();
                    var active=links.FirstOrDefault(b=>b.id==selectedFriend)??links.FirstOrDefault();
                    selectedFriend=active?.id??default;
                    Draw(old!=active||head.Children.Count==0);
                    nextList=DateTime.UtcNow.AddSeconds(15);
                }
                var b=links.FirstOrDefault(x=>x.id==selectedFriend&&x.accepted&&x.blocked_by==null);
                if(b!=null)await Letters(b);
                state.Text="Друзья   "+links.Count(x=>x.accepted&&x.blocked_by==null)+"     Заявки   "+links.Count(x=>!x.accepted&&x.blocked_by==null);
            }catch{state.Text="Нет связи. Повторяем...";nextList=DateTime.MinValue;throw;}
        }
        refreshFriends=()=>{if(Here())SocialWork(Update,true);};
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{if(Here()&&!socialBusy)SocialWork(Update);}));
    }
}
