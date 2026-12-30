using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LauncherLab;
public partial class MainWindow
{
    record Room(Guid id,string title,string icon,string role,bool unread);
    record Member(Guid id,string name,string role,bool ready,bool typing,DateTimeOffset? seen);
    record GroupPost(Guid id,Guid author,string body,DateTimeOffset sent,bool shared,string? quote,int likes);
    record Lobby(string role,int epoch,Guid? pin,Member[] members,GroupPost[] posts);
    bool showGroups;
    Guid groupId;
    void OpenGroups(){showGroups=true;Go(13);}
    void GroupPage(Social api){
        int page=generation;
        bool Here()=>page==generation&&current==13&&social==api;
        Guid? reply=null;
        Room[] rooms=[];
        Lobby? lobby=null;
        Guid loaded=Guid.Empty;
        bool loading=false,sending=false,refreshPending=false;
        int revision=0;
        long typingAt=0;
        Guid? acknowledged=null;var create=ActionButton("+ Создать группу",()=>{},true);var root=Screen("Группы",Line(ActionButton("Личные чаты",()=>Go(13)),Gap(create,8)));
        var side=new StackPanel{Width=280};var chat=new StackPanel{Width=678};
        root.Children.Add(Line(Box(side,20),Gap(Box(chat,20),14)));
        var hint=Text("Загрузка…",16,muted);side.Children.Add(hint);
        var directory=List(side,380);
        var header=new StackPanel{Height=100};chat.Children.Add(header);
        var feed=List(chat,242);
        var status=Text("",16,muted);chat.Children.Add(Gap(status,0,6));
        var input=Field("","Написать в группу");input.Width=424;input.MaxLength=500;
        var send=ActionButton("Отправить",()=>{},true);
        var cancel=ActionButton("×",()=>{reply=null;status.Text="";});
        var form=Line(input,Gap(send,6),Gap(cancel,6));chat.Children.Add(Gap(form,0,6));form.Visibility=Visibility.Hidden;
        Task<JsonElement> Call(string op,Guid? r=null,Guid? t=null,string? v=null,string? extra=null)
            =>api.Change("rpc/groups12",new{op,r,t,v,extra});
        string Name(Guid id)=>lobby?.members.FirstOrDefault(x=>x.id==id)?.name??"Бывший участник";
        bool Manager()=>lobby?.role is "owner" or "admin";
        async void Act(string op,Guid? target=null,string? text=null,string? extra=null){
            if(sending||!Here())return;
            var id=groupId;sending=true;
            revision++;
            var owner=popup;
            try{
                var result=await Call(op,op=="create"?null:id,target,text,extra);
                if(!Here()||id!=groupId)return;
                if(op=="create")groupId=result.GetGuid();
                if(op is "delete" or "leave")groupId=Guid.Empty;
                if(op=="send"&&extra==null&&input.Text.Trim()==text&&reply==target){input.Clear();reply=null;}
                if(owner!=popup)return;
                if(op is not ("ready" or "reset")&&(op!="send"||extra!=null))Dismiss();
                if(op=="download"){ShowSharedPack(result.GetString()!);return;}
                status.Text="";
            }catch{if(Here())Notice("Группы","Действие не выполнено. Проверь связь и права в группе.");}
            finally{sending=false;if(Here())Refresh();}
        }
        void Send(){
            if(!sending&&lobby!=null&&!string.IsNullOrWhiteSpace(input.Text))Act("send",reply,input.Text.Trim());
        }
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Send();}};
        input.TextChanged+=async (_,_)=>{
            if(lobby==null||input.Text.Length==0||Environment.TickCount64<typingAt)return;
            typingAt=Environment.TickCount64+3000;
            try{await Call("typing",groupId);}catch{}
        };
        void EditRoom(Room? room){
            var d=Dialog(room==null?"Новая группа":"Оформление",630);
            var title=Field(room?.title??"","Название группы");title.MaxLength=24;d.Children.Add(title);
            string icon=room?.icon??"grass";
            var icons=Line();
            void Icons(){
                icons.Children.Clear();
                foreach(var key in new[]{"grass","crystal","chest"}){
                    var btn=ButtonFor(Sprite(key,48),()=>{icon=key;Icons();},key,icon==key?accent:surface);
                    icons.Children.Add(Gap(btn,0,0,8));
                }
            }
            Icons();d.Children.Add(Gap(icons,0,14));
            d.Children.Add(Gap(Explain("До 16 участников. Новые участники увидят историю чата и опубликованные сборки."),0,12));
            d.Children.Add(Gap(Line(ActionButton(room==null?"Создать":"Сохранить",()=>{
                if(title.Text.Trim().Length>0)Act(room==null?"create":"rename",null,title.Text.Trim(),icon);
            },true),Gap(ActionButton("Отмена",Dismiss),8)),0,16));
        }
        async void Invite(){
            var id=groupId;
            var d=Dialog("Кого пригласить?",690);var owner=popup;
            var list=List(d,300);
            d.Children.Add(ActionButton("Закрыть",Dismiss));
            try{
                var view=await api.Snapshot(Guid.Empty);
                if(!Here()||popup!=owner||id!=groupId||lobby==null)return;
                foreach(var link in view.links.Where(x=>x.accepted&&x.blocked_by==null)){
                    var peer=link.sender==api.Me?link.recipient:link.sender;
                    if(lobby.members.Any(x=>x.id==peer))continue;
                    var name=view.names.FirstOrDefault(x=>x.id==peer)?.login??"Друг";
                    list.Children.Add(Gap(ActionButton("+   "+name,()=>Act("invite",peer)),0,6));
                }
                if(list.Children.Count==0)list.Children.Add(Explain("Нет других друзей для приглашения."));
            }catch{if(popup==owner)list.Children.Add(Explain("Не удалось загрузить друзей."));}
        }
        void Members(Room room){
            if(lobby==null)return;
            var d=Dialog("Участники   /   "+room.title,840);
            var list=List(d,255);
            foreach(var m in lobby.members.OrderByDescending(x=>x.role=="owner")){
                var role=m.role switch{"invite"=>"Приглашён","owner"=>"Владелец","admin"=>"Админ",_=>"Участник"};
                var label=Text(m.name+"  /  "+role+(m.ready?"  ✓":""),16,m.ready?accent:ink);label.Width=330;
                var row=Line(label);
                if(m.id!=api.Me&&m.role!="owner"&&Manager()){
                    if(lobby.role=="owner"&&m.role!="invite")row.Children.Add(ActionButton(m.role=="admin"?"Снять права":"В админы",()=>Act("admin",m.id)));
                    if(m.role!="admin"||lobby.role=="owner")row.Children.Add(Gap(ActionButton("Убрать",()=>Act("kick",m.id)),6));
                }
                list.Children.Add(Gap(row,0,8));
            }
            var tools=Line();
            if(Manager()){
                tools.Children.Add(ActionButton("+ Друг",Invite,true));
                tools.Children.Add(Gap(ActionButton("Новый раунд",()=>Act("reset")),6));
            }
            bool own=lobby.role=="owner";
            if(own)tools.Children.Add(Gap(ActionButton("Оформление",()=>EditRoom(room)),6));
            tools.Children.Add(Gap(ActionButton(own?"Удалить":"Выйти",()=>{
                var ask=Dialog(own?"Удалить группу и всю переписку?":"Покинуть группу?",730);
                ask.Children.Add(Line(ActionButton("Отмена",Dismiss),Gap(ActionButton(own?"Удалить группу":"Выйти",()=>Act(own?"delete":"leave")),8)));
            }),6));
            tools.Children.Add(Gap(ActionButton("Назад",Dismiss),6));d.Children.Add(Gap(tools,0,12));
        }
        async void Library(){
            if(lobby==null)return;
            var idNow=groupId;
            var d=Dialog("Сборки группы",790);var list=List(d,260);
            var view=popup;
            try{
                var results=await api.Change("rpc/group_library12",new{r=idNow});
                if(popup!=view||!Here()||idNow!=groupId)return;
                foreach(var m in results.EnumerateArray()){
                    var mid=m.GetProperty("id").GetGuid();
                    list.Children.Add(Gap(ActionButton(m.GetProperty("body").GetString()??"Сборка",()=>Act("download",mid)),0,6));
                }
                if(list.Children.Count==0)list.Children.Add(Explain("Поделись сборкой. Участники получат список файлов Modrinth без миров и настроек."));
            }catch{list.Children.Add(Explain("Не удалось загрузить библиотеку."));}
            d.Children.Add(Gap(Line(ActionButton("+ Поделиться",()=>{
                var choose=Dialog("Выбери сборку",740);var packs=List(choose,280);
                foreach(var p in cfg.Packs.Where(x=>!x.Standalone))packs.Children.Add(Gap(ActionButton(p.Name+" / "+p.Version,async ()=>{
                    var id=groupId;var owner=popup;
                    try{
                        var data=await Manifest(p);
                        if(Here()&&id==groupId&&owner==popup)Act("send",null,"Сборка  /  "+p.Name+"  /  "+p.Version,data);
                    }catch(Exception e){if(Here())Notice("Сборка",SafeMessage(e));}
                }),0,6));
                if(packs.Children.Count==0)packs.Children.Add(Explain("Сначала создай сборку в разделе «Мои сборки»."));
                choose.Children.Add(ActionButton("Отмена",Dismiss));
            },true),Gap(ActionButton("Назад",Dismiss),8)),0,10));
        }
        const string prefix="Мир Steam  /  ";
        async void RoundPack()
        {
            var id=groupId;
            var panel=Dialog("Сборка раунда",800);
            panel.Children.Add(Explain("Выбор заменит закреплённое сообщение и сбросит готовность участников."));
            var list=List(panel,210);
            var view=popup;
            try
            {
                var files=await api.Change("rpc/group_library12",new{r=id});
                if(id!=groupId||popup!=view||!Here())return;
                foreach(var post in files.EnumerateArray())
                {
                    var itemId=post.GetProperty("id").GetGuid();
                    var label=post.GetProperty("body").GetString()??"Сборка";
                    list.Children.Add(Gap(ActionButton(label,async ()=>{
                        if(sending||groupId!=id)return;
                        sending=true;
                        revision++;
                        try
                        {
                            await Call("reset",id);
                            if(lobby?.pin!=itemId)await Call("pin",id,itemId);
                            if(popup==view)Dismiss();
                        }
                        catch {if(popup==view)Notice("Лобби","Не удалось выбрать сборку. Проверь готовность и права группы.");}
                        finally {sending=false;if(Here())Refresh();}
                    }),0,6));
                }
                if(list.Children.Count==0)list.Children.Add(Explain("В библиотеке пока нет сборок."));
            }
            catch {list.Children.Add(Explain("Не удалось загрузить список."));}
            panel.Children.Add(Line(ActionButton("Библиотека",Library),Gap(ActionButton("Назад",Dismiss),8)));
        }
        async void SyncRound(Guid post)
        {
            var id=groupId;
            var round=lobby?.epoch;
            var owner=popup;
            try
            {
                var file=await Call("download",id,post);
                if(owner!=popup||!Here()||id!=groupId)return;
                SyncPanel(file.GetString()!,()=>{
                    if(id!=groupId||lobby?.epoch!=round||lobby?.pin!=post){Notice("Раунд изменился","Сверь сборку ещё раз.");return;}
                    Act("ready",null,"yes");
                });
            }
            catch {if(Here())Notice("Сверка","Не удалось открыть сборку группы.");}
        }
        void OpenParty()
        {
            var id=groupId;
            PartyPanel(()=>Here()&&id==groupId?lobby:null,api.Me,RoundPack,GroupGame,SyncRound,
                value=>Act("ready",null,value?"yes":"no"),()=>Act("reset"));
        }
        void GroupGame(){
            var pack=cfg.Packs.FirstOrDefault(x=>x.Id==playingPack);
            var d=Dialog("Пригласить группу",760);
            var hint=Explain("Мир откроется для локальной сети. Адрес сохранится в истории чата и будет виден новым участникам. Приглашай только знакомых.");
            d.Children.Add(hint);
            if(pack!=null&&running&&lobby!=null)
            {
                var other=lobby.members.Where(x=>x.id!=api.Me&&x.role!="invite").ToArray();
                var owner=popup;
                if(other.Length>0)d.Children.Add(Gap(ActionButton("Пригласить одного друга",async ()=>{
                    try
                    {
                        var view=await api.Snapshot(Guid.Empty);
                        if(owner!=popup||!Here())return;
                        var choose=Dialog("Кого пригласить?",710);
                        var list=List(choose,230);
                        foreach(var player in other)
                        {
                            var bond=view.links.FirstOrDefault(x=>x.accepted&&x.blocked_by==null&&(x.sender==player.id||x.recipient==player.id));
                            if(bond!=null)list.Children.Add(Gap(ActionButton(player.name,()=>DirectOffer(api,bond.id,player.name)),0,5));
                        }
                        if(list.Children.Count==0)list.Children.Add(Explain("Для прямого приглашения добавь участника в друзья."));
                        choose.Children.Add(ActionButton("Назад",Dismiss));
                    }
                    catch{if(Here())Notice("Лобби","Не удалось загрузить список друзей.");}
                }),0,10));
            }
            if(pack!=null&&HasSteam(pack)&&running){
                var owner=popup;
                var send=ActionButton("Пригласить всех в мир Steam",()=>{},true);
                send.Click+=async (_,_)=>{
                    send.IsEnabled=false;
                    try{
                        var address=await PublishSteam(pack);
                        if(popup==owner&&running&&playingPack==pack.Id)Act("send",null,prefix+SteamLabel(pack)+"  /  "+address);
                    }catch(Exception ex){hint.Text=SafeMessage(ex);}
                    finally{send.IsEnabled=true;}
                };
                d.Children.Add(Gap(send,0,15));
            }else d.Children.Add(Gap(Explain("Запусти совместимую сборку через Steam P2P.",accent),0,15));
            d.Children.Add(Gap(Line(ActionButton("Выбор режима",()=>PlayTogether()),Gap(ActionButton("Назад",Dismiss),8)),0,15));
        }
        void Options(GroupPost m){
            var d=Dialog(Name(m.author),730);
            d.Children.Add(Explain(m.body.Length>120?m.body[..120]+"…":m.body));
            var row=Line(ActionButton("Ответить",()=>{Dismiss();reply=m.id;status.Text="Ответ для "+Name(m.author);input.Focus();},true),Gap(ActionButton("Нравится  "+m.likes,()=>Act("like",m.id)),8));
            if(Manager())row.Children.Add(Gap(ActionButton(lobby?.pin==m.id?"Открепить":"Закрепить",()=>Act("pin",m.id)),8));
            row.Children.Add(Gap(ActionButton("Назад",Dismiss),8));d.Children.Add(Gap(row,0,12));
        }
        void Draw(Room? room,Lobby? data,bool changed){
            var previous=lobby;
            lobby=data;header.Children.Clear();
            if(changed){input.Clear();reply=null;status.Text="";feed.Children.Clear();}
            form.Visibility=data==null?Visibility.Hidden:Visibility.Visible;
            if(room==null){
                header.Children.Add(Type("Собери компанию",24,accent));
                header.Children.Add(Gap(Explain("Создай группу и пригласи друзей. Здесь будут сообщения, сборки и готовность к игре."),0,14));return;
            }
            if(data==null){
                header.Children.Add(Type(room.title,24));
                header.Children.Add(Gap(Line(ActionButton("Вступить",()=>Act("accept"),true),Gap(ActionButton("Отклонить",()=>Act("leave")),8)),0,12));return;
            }
            var members=data.members.Where(x=>x.role!="invite").ToArray();
            var ready=members.Count(x=>x.ready);
            var me=members.First(x=>x.id==api.Me);
            var title=Text(room.title,20,accent);title.Width=310;title.TextTrimming=TextTrimming.CharacterEllipsis;
            var count=Text("Готовы  "+ready+" / "+members.Length,16,ready==members.Length?accent:muted);
            header.Children.Add(Line(title,count));
            header.Children.Add(Gap(Line(ActionButton(me.ready?"Не готов":"Я готов",()=>Act("ready",null,me.ready?"no":"yes"),!me.ready),
                Gap(ActionButton("Участники",()=>Members(room)),6),Gap(ActionButton("Сборки",Library),6),
                Gap(ActionButton("Лобби",OpenParty),6)),0,10));
            if(reply==null){
                var typing=members.FirstOrDefault(x=>x.id!=api.Me&&x.typing);
                status.Text=typing!=null?typing.name+" печатает…":ready==members.Length?"Все готовы!":"Нажми на сообщение, чтобы ответить или поставить реакцию.";
            }
            if(!changed&&previous!=null&&data.pin==previous.pin&&previous.posts.SequenceEqual(data.posts)&&previous.members.SequenceEqual(data.members))return;
            var scroll=(ScrollViewer)feed.Parent;
            bool bottom=changed||scroll.ScrollableHeight-scroll.VerticalOffset<30;
            feed.Children.Clear();
            if(data.posts.Length==0){
                feed.Children.Add(Explain("Здесь пока тихо. Напиши первое сообщение."));
                if(Manager())feed.Children.Add(Gap(ActionButton("Пригласить друзей",Invite,true),0,16));
            }
            foreach(var m in data.posts.OrderByDescending(x=>x.id==data.pin)){
                bool own=m.author==api.Me;
                var box=new StackPanel{Width=570};
                var views=members.Count(x=>x.id!=api.Me&&x.seen>=m.sent);
                var meta=(data.pin==m.id?"Закреплено   /   ":"")+Name(m.author)+"  "+m.sent.ToLocalTime().ToString("HH:mm")+(m.likes>0?"   +"+m.likes:"")+(own&&views>0?"   Прочитали "+views:"");
                box.Children.Add(Text(meta,16,own?accent:muted));
                if(m.quote!=null)box.Children.Add(Explain("› "+m.quote,muted));
                box.Children.Add(Gap(Explain(m.body,ink),0,5));
                var button=ButtonFor(box,()=>Options(m),"Сообщение",own?surface:panel);button.Padding=new Thickness(10);
                feed.Children.Add(Gap(button,0,4));
                if(!own&&m.body.StartsWith(prefix,StringComparison.Ordinal)&&DateTimeOffset.UtcNow-m.sent<TimeSpan.FromMinutes(10)){
                    var details=m.body[prefix.Length..].Split("  /  ");
                    if(details.Length!=2)continue;
                    var pair=details[0].Split(' ');
                    if(pair.Length!=2||!SteamBuilds.ContainsKey((pair[1],pair[0].ToLowerInvariant())))continue;
                    var address=details[1];
                    if(SteamAddress("[CHAT] World open: "+address)==address)
                        feed.Children.Add(ActionButton("Присоединиться через Steam",()=>{
                            if(DateTimeOffset.UtcNow-m.sent>TimeSpan.FromMinutes(10)){Notice("Мир","Попроси новое приглашение.");return;}
                            JoinDialog(address+"\n"+pair[1]+"\nsteam-p2p\n"+pair[0].ToLowerInvariant());
                        },true));
                }
                if(m.shared)feed.Children.Add(ActionButton("Открыть сборку",()=>Act("download",m.id)));
            }
            if(bottom)scroll.ScrollToEnd();
        }
        async void Refresh(){
            if(!Here()||sending)return;
            if(loading){refreshPending=true;return;}
            loading=true;
            refreshPending=false;
            var requested=groupId;
            var snapshot=revision;
            try{
                var all=(await Call("index")).Deserialize<Room[]>()??[];
                if(!Here()||sending||requested!=groupId||snapshot!=revision)return;
                var room=all.FirstOrDefault(x=>x.id==requested)??all.FirstOrDefault();
                Lobby? data=room!=null&&room.role!="invite"?(await Call("view",room.id)).Deserialize<Lobby>():null;
                if(!Here()||sending||requested!=groupId||snapshot!=revision)return;
                groupId=room?.id??Guid.Empty;
                bool changed=loaded!=groupId||lobby==null||data==null;
                if(changed||!rooms.SequenceEqual(all)){
                    rooms=all;directory.Children.Clear();
                    foreach(var item in all){
                        var label=new StackPanel{Width=177};
                        label.Children.Add(Explain(item.title,ink));
                        label.Children.Add(Text(item.role=="invite"?"Приглашение":item.unread?"Новые сообщения":"Чат и лобби",16,item.unread?accent:muted));
                        var btn=ButtonFor(Line(Sprite(item.icon,38),Gap(label,10)),()=>{
                            if(sending||item.id==groupId)return;
                            groupId=item.id;Refresh();
                        },item.title,item.id==groupId?surface:panel);
                        btn.Padding=new Thickness(9);directory.Children.Add(Gap(btn,0,6));
                    }
                }
                loaded=groupId;hint.Text="Мои группы   "+all.Length;
                Draw(room,data,changed);
                var latest=data?.posts.LastOrDefault();
                if(latest!=null&&latest.id!=acknowledged&&IsActive&&popup==null&&((ScrollViewer)feed.Parent).ScrollableHeight-((ScrollViewer)feed.Parent).VerticalOffset<35){
                    await Call("read",groupId,latest.id);acknowledged=latest.id;
                }
            }catch(Exception ex){if(inspect)File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"group-error.log"),ex.ToString());if(Here())hint.Text="Нет связи. Повторяем…";}
            finally
            {
                loading=false;
                if(Here()&&!sending&&(refreshPending||snapshot!=revision||requested!=groupId&&loaded!=groupId))
                    Refresh();
            }
        }
        send.Click+=(_,_)=>Send();create.Click+=(_,_)=>EditRoom(null);refreshFriends=Refresh;Refresh();
    }
}
