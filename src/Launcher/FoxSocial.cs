using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace LauncherLab;

public partial class MainWindow
{
    // Use a versioned postcard in an ordinary private message. Only cosmetic
    // selections and a presence bit for each item cross the device boundary.
    const string Postmark = "Лисья почта 8to1 • ";
    sealed record Postcard(string Name,int Coat,int Hat,int Wear,int Room,int Decor,ulong Collection,
        int Route=-1,long End=0,int Gift=-1,bool Joined=false,byte[]? Plan=null,int Nature=0)
    {
        public string Caption => Gift>=0 ? "Подарок   /   "+FoxFindName(Gift) :
            Route>=0 ? (Joined?"Идём вместе   /   ":"Экспедиция   /   ")+JourneyNames[Route] :
            "В гости к лисе   /   "+Name;

        public FoxSave Visitor()
        {
            var f=new FoxSave{Name=Name,Coat=Coat,Hat=Hat,ExtraWear=Wear,Room=Room,Cottage=Decor};
            if(Plan!=null)f.FloorPlan=Plan;
            for(int i=0;i<FoxSave.TotalFinds;i++)
                if((Collection&(1UL<<i))!=0){
                    if(i<FoxSave.Count)f.Finds[i]=1;
                    else f.BonusFinds[i-FoxSave.Count]=1;
                }
            return f;
        }
    }

    static Postcard FoxCard(FoxSave f,bool journey=false,int gift=-1,bool joined=false)
    {
        ulong collection=0;
        for(int i=0;i<FoxSave.TotalFinds;i++)if(f.HasFind(i))collection|=1UL<<i;
        return new(f.Name,f.Coat,f.Hat,f.ExtraWear,f.Room,f.Cottage,collection,
            journey?f.JourneyRoute:-1,journey?f.JourneyEnd:0,gift,joined,f.FloorPlan,f.Nature);
    }

    static string WriteCard(Postcard card)
    {
        var data=Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(card,new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
        var body=Postmark+data;
        if(body.Length>500||ReadCard(body)==null)throw new InvalidOperationException("Проверь имя и облик лисы.");
        return body;
    }

    static Postcard? ReadCard(string body)
    {
        if(body.Length>500||!body.StartsWith(Postmark,StringComparison.Ordinal))return null;
        try{
            var c=JsonSerializer.Deserialize<Postcard>(Convert.FromBase64String(body[Postmark.Length..]));
            if(c==null||string.IsNullOrWhiteSpace(c.Name)||c.Name.Length>14||c.Name.Any(char.IsControl)||
                c.Coat is <0 or >7||c.Hat is <0 or >7||c.Wear is <0 or >255||c.Room is <0 or >65535||
                c.Plan!=null&&!FoxSave.ValidPlan(c.Plan)||c.Nature is <0 or >3||
                c.Route is < -1 or >5||c.Gift is < -1 or >= FoxSave.Count||c.End<0||
                (c.Route<0)!=(c.End==0)||c.Joined&&c.Route<0||
                c.Gift>=0&&(c.Route>=0||(c.Collection&(1UL<<c.Gift))==0))return null;
            return c;
        }catch(Exception e)when(e is JsonException or FormatException){return null;}
    }

    FoxSave? guestFox;
    void PlaceGuestFox(Canvas sky)
    {
        if(guestFox is not {} guest)return;
        var sprite=Sharp(Camp.Fox(true,guest.Coat,guest.Hat,extraWear:guest.ExtraWear),100);
        sky.Children.Add(sprite);
        sprite.RenderTransformOrigin=new Point(.5,.5);
        var mirror=new ScaleTransform();
        sprite.RenderTransform=mirror;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        int frame=0;
        bool onRight=outdoorFoxX<930;
        double x=onRight?outdoorFoxX+110:outdoorFoxX-96;
        var poses=Enumerable.Range(0,8).Select(i=>Camp.Fox(true,guest.Coat,guest.Hat,0,(int)Math.Round(2*Math.Sin(i*Math.PI/4)),i==6,extraWear:guest.ExtraWear)).ToArray();
        void Draw()
        {
            bool animate=AnimateWorld&&!cfg.Fox.ReducedMotion&&IsActive&&popup==null;
            bool home=cfg.Fox.JourneyEnd<=FoxNow;
            if(outdoorFoxX>945)onRight=false;
            if(outdoorFoxX<860)onRight=true;
            double target=home?Math.Clamp(outdoorFoxX+(onRight?107:-88),720,1047):900;
            x=animate?x+Math.Clamp(target-x,-16,16):target;
            mirror.ScaleX=onRight?1:-1;
            Canvas.SetLeft(sprite,Math.Round(x));
            Canvas.SetTop(sprite,455-(animate&&home&&frame%52<8?Math.Round(15*Math.Sin(Math.PI*(frame%52)/8)):0));
            sprite.Source=poses[animate?(frame/2)%8:0];
            frame++;
        }
        timer.Tick+=(_,_)=>{if(WindowState!=WindowState.Minimized)Draw();};
        sprite.Loaded+=(_,_)=>{Draw();timer.Start();};
        sprite.Unloaded+=(_,_)=>timer.Stop();
    }

    void FoxFriends()
    {
        var d=Dialog("Лисья почта",790);
        if(guestFox is {} guest)
            d.Children.Add(Gap(ActionButton("Проводить домой   /   "+guest.Name,()=>{guestFox=null;Go(0);FoxHouse();}),0,0,0,12));
        if(social is not {Registered:true} api||!cfg.SocialEnabled){
            d.Children.Add(Explain("Чтобы приглашать лис в гости и звать друзей в поход, войди в разделе «Друзья»."));
            d.Children.Add(Gap(Line(ActionButton("Друзья",()=>Go(13),true),Gap(ActionButton("В домик",FoxHouse),10)),0,16));
            return;
        }
        d.Children.Add(Explain("Выбери друга для открытки, подарка или совместной экспедиции."));
        var list=List(d,232);
        list.Children.Add(Explain("Открываем список друзей…"));
        d.Children.Add(Gap(Line(ActionButton("Мои чаты",()=>Go(13)),Gap(ActionButton("В домик",FoxHouse),10)),0,12));
        var owner=popup;
        async Task Load()
        {
            try{
                var view=await api.Snapshot(Guid.Empty);
                if(owner!=popup)return;
                list.Children.Clear();
                foreach(var bond in view.links.Where(b=>b.accepted&&b.blocked_by==null)){
                    var peer=bond.sender==api.Me?bond.recipient:bond.sender;
                    var name=view.names.FirstOrDefault(x=>x.id==peer)?.login??"Друг";
                    list.Children.Add(Gap(ActionButton(name,()=>FoxLetter(api,bond,name)),0,6));
                }
                if(list.Children.Count==0)list.Children.Add(Explain("Добавь первого друга через «Мои чаты»."));
            }catch{
                if(owner!=popup)return;
                list.Children.Clear();list.Children.Add(ActionButton("Нет связи. Повторить",FoxFriends));
            }
        }
        _=Load();
    }

    void FoxLetter(Social api,Social.Bond bond,string friend)
    {
        var f=cfg.Fox;
        var d=Dialog("Открытка   /   "+friend,810);
        d.Children.Add(Explain("Друг увидит домик, характер лисы и коллекцию на момент отправки. Для новой расстановки мебели нужна версия 0.16.0."));
        void Send(Postcard card)
        {
            var owner=popup;
            SocialWork(async()=>{
                await api.Change("letters",new{bond=bond.id,body=WriteCard(card)});
                if(owner!=popup)return;
                selectedFriend=bond.id;Go(13);Notify("Открытка отправлена",friend);
            });
        }
        var actions=Line(ActionButton("Позвать в гости",()=>Send(FoxCard(f)),true));
        if(f.JourneyEnd>FoxNow)
            actions.Children.Add(Gap(ActionButton("Позвать в экспедицию",()=>{
                if(f.JourneyEnd>FoxNow)Send(FoxCard(f,true));else FoxJourneys();
            }),10));
        d.Children.Add(Gap(actions,0,16));
        d.Children.Add(Gap(Text("Поделиться копией из первой коллекции",16,muted),0,18,0,6));
        var gifts=List(d,188);
        for(int i=0;i<FoxSave.Count;i++){
            int index=i;
            if(!f.HasFind(index))continue;
            gifts.Children.Add(Gap(ActionButton("Подарить   /   "+things[index],()=>Send(FoxCard(f,gift:index))),0,6));
        }
        if(gifts.Children.Count==0)gifts.Children.Add(Explain("Первый подарок появится после 30 минут игры."));
        d.Children.Add(Gap(ActionButton("Назад",FoxFriends),0,12));
    }

    void ViewFoxCard(Social api,Social.Bond bond,string friend,Postcard card,bool own)
    {
        var f=cfg.Fox;
        var visitor=card.Visitor();
        var body=Dialog("Лисья почта   /   "+visitor.Name,980);
        var scene=new Grid{Width=448,Height=304};
        scene.Children.Add(RoomView(visitor,true));
        var other=Sharp(Camp.Fox(true,f.Coat,f.Hat,extraWear:f.ExtraWear),120);
        other.RenderTransformOrigin=new Point(.5,.5);
        other.RenderTransform=new ScaleTransform(-1,1);
        other.IsHitTestVisible=false;
        other.VerticalAlignment=VerticalAlignment.Bottom;other.HorizontalAlignment=visitor.AnchorX(2)>224?HorizontalAlignment.Left:HorizontalAlignment.Right;
        if(!own)scene.Children.Add(other);
        var right=new StackPanel{Width=440};
        right.Children.Add(Text(NatureNames[card.Nature]+"   /   Находки   "+visitor.FoundTotal()+" / "+FoxSave.TotalFinds,16,accent));
        var list=List(right,270);
        for(int i=0;i<FoxSave.TotalFinds;i++)
            if(visitor.HasFind(i))list.Children.Add(Line(FoxFindArt(i,38),Gap(Text(FoxFindName(i)),10)));
        body.Children.Add(Gap(Line(scene,Gap(right,24)),0,0,0,16));
        if(!own&&card.Route>=0&&!card.Joined){
            bool valid=f.JourneyEnd==0&&card.End>FoxNow&&card.End-FoxNow<=FoxSave.TripMinutes[card.Route]*60+120;
            var join=ActionButton("Присоединиться",()=>{
                if(!f.JoinJourney(card.Route,FoxNow,card.End,friend)){FoxJourneys();return;}
                Save();
                var confirmation=FoxCard(f,true,joined:true);
                Go(0);FoxJourneys();
                SocialWork(()=>api.Change("letters",new{bond=bond.id,body=WriteCard(confirmation)}));
            },true);
            join.IsEnabled=valid;
            body.Children.Add(Gap(Line(join,Gap(Text(!valid?card.End<=FoxNow?"Поход завершён":"Сначала заверши свой поход":JourneyNames[card.Route]+"   /   "+FoxDuration(card.End-FoxNow)),12)),0,0,0,8));
            if(valid)body.Children.Add(Gap(Text("В ответ отправится открытка с твоей лисой, домиком и коллекцией.",16,muted),0,0,0,10));
        }
        if(!own&&card.Gift>=0){
            int id=card.Gift;
            var get=ActionButton(f.HasFind(id)?"Уже есть   /   "+things[id]:"Принять   /   "+things[id],()=>{
                f.Finds[id]=Math.Max(1,f.Finds[id]);Save();FoxSound("gift");ViewFoxCard(api,bond,friend,card,false);
            },true);
            get.IsEnabled=!f.HasFind(id);
            body.Children.Add(Gap(Line(get,Gap(ActionButton("Отправить в ответ",()=>FoxLetter(api,bond,friend)),10)),0,0,0,10));
        }
        var tools=Line();
        if(!own)tools.Children.Add(Gap(ActionButton("В альбом",()=>{
            f.Remember("В гостях у лисы "+visitor.Name,21,visit:WriteCard(card));
            Save();FoxAlbum();
        }),0,0,10));
        if(!own)tools.Children.Add(Gap(ActionButton("Позвать на главную",()=>{guestFox=visitor;Go(0);},true),0,0,0,10));
        tools.Children.Add(ActionButton("Фото PNG",()=>SaveFoxPhoto(FoxPicture(scene))));
        tools.Children.Add(Gap(ActionButton("Закрыть",Dismiss),10));
        body.Children.Add(tools);
    }
}
