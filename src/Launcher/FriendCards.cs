using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    const string PlayerCardPrefix="Профиль 8to1 • ";
    sealed record PlayerCard(string Status,string Pack,string Fox,int Coat,int Hat,int Background,int Found,int Medals);
    static readonly (long Seconds,string Name)[] DuoGoals=[
        (60,"Первый привал"),(900,"В одной команде"),(3600,"Первый час"),(18000,"Напарники"),
        (36000,"Десять часов"),(90000,"Экспедиция"),(180000,"Старые друзья"),(360000,"Сто часов вместе")];
    static PlayerCard? ReadPlayerCard(string text)
    {
        if(text.Length>500||!text.StartsWith(PlayerCardPrefix,StringComparison.Ordinal))return null;
        try
        {
            var card=JsonSerializer.Deserialize<PlayerCard>(Convert.FromBase64String(text[PlayerCardPrefix.Length..]));
            return card is {Status.Length:<=36,Pack.Length:<=36,Fox.Length:<=24,Coat:>=0 and <8,Hat:>=0 and <=7,
                Background:>=0 and <3,Found:>=0 and <=56,Medals:>=0 and <=8}?card:null;
        }
        catch(Exception e) when(e is FormatException or JsonException){return null;}
    }
    static string EncodeCard(PlayerCard card)=>PlayerCardPrefix+Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(card,
        new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));

    void PlayerPanel(string name,PlayerCard card,Action? back=null)
    {
        var panel=Dialog("Профиль   /   "+name,740);
        var scene=new Grid{Width=244,Height=122};
        scene.Children.Add(CoverImage(new[]{"День","Ночь","Осень"}[card.Background],244));
        var fox=Sharp(Camp.Fox(true,card.Coat,card.Hat),102);
        fox.VerticalAlignment=VerticalAlignment.Bottom;
        scene.Children.Add(fox);
        var details=new StackPanel{Width=390};
        details.Children.Add(Explain(card.Status==""?"Играю в 8to1":card.Status,ink));
        if(card.Pack!="")details.Children.Add(Gap(Explain("Любимая сборка   /   "+card.Pack),0,10));
        details.Children.Add(Gap(Explain($"Лиса   /   {card.Fox}\nНаходки   {card.Found} из 56   ·   Вместе   {card.Medals} из 8",brandColor),0,12));
        panel.Children.Add(Line(scene,Gap(details,16)));
        panel.Children.Add(Gap(ActionButton("Назад",back??Dismiss),0,14));
    }

    void DuoPanel(string name,long seconds)
    {
        var panel=Dialog("Вместе   /   "+name,760);
        panel.Children.Add(Explain("Время соединения через 8to1 на этом ПК   /   "+PlayTime(seconds)));
        var list=List(panel,310);
        for(int i=0;i<DuoGoals.Length;i++)
        {
            var goal=DuoGoals[i];
            bool done=seconds>=goal.Seconds;
            var caption=Text(goal.Name,16,done?brandColor:ink);caption.Width=280;
            list.Children.Add(Gap(Box(Line(FoxFindArt(48+i,32,!done),Gap(caption,14),Text(done?"Открыто":"Осталось "+PlayTime(goal.Seconds-seconds),15,muted)),10),0,5,12));
        }
        panel.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,12));
    }

    void EditPlayerCard(Action<string> send,long seconds)
    {
        var panel=Dialog("Моя карточка",790);
        panel.Children.Add(Explain("Друг получит эту карточку в личном чате. Она покажет лису, число находок и общих достижений."));
        var status=Field(cfg.PlayerBio,"Статус");status.MaxLength=36;status.Width=435;
        panel.Children.Add(Gap(Line(Text("Подпись",16,muted),Gap(status,18)),0,14));
        var packs=cfg.Packs.Where(p=>!p.Standalone).ToList();
        var selected=packs.FindIndex(p=>p.Id==cfg.FavoriteInstance);
        var favorite=Line();panel.Children.Add(Gap(favorite,0,10));
        int background=Math.Clamp(cfg.ProfileScene,0,2);
        var scenes=Line();panel.Children.Add(Gap(scenes,0,12));
        string Favorite()=>selected<0?"":packs[selected].Name;
        void Draw()
        {
            favorite.Children.Clear();scenes.Children.Clear();
            favorite.Children.Add(ActionButton(selected<0?"Любимая сборка   /   скрыта":"Сборка   /   "+Favorite(),()=>{
                selected=selected+1>=packs.Count?-1:selected+1;Draw();
            }));
            foreach(var (id,title) in new[]{(0,"День"),(1,"Ночь"),(2,"Осень")})
                scenes.Children.Add(Gap(ActionButton(title,()=>{background=id;Draw();},background==id),0,0,8));
        }
        Draw();
        string Clip(string value,int length)=>value[..Math.Min(length,value.Length)];
        PlayerCard Card()=>new(Clip(status.Text.Trim(),36),Clip(Favorite(),36),Clip(cfg.Fox.Name,24),cfg.Fox.Coat,cfg.Fox.Hat,background,
            cfg.Fox.FoundTotal(),DuoGoals.Count(x=>seconds>=x.Seconds));
        panel.Children.Add(Gap(Line(ActionButton("Просмотр",()=>{
            ShowPreview(Card());
        }),Gap(ActionButton("Отправить",()=>{
            var text=EncodeCard(Card());
            if(ReadPlayerCard(text)==null){Notify("Профиль","Сократи подпись и название сборки.");return;}
            cfg.PlayerBio=status.Text;cfg.ProfileScene=background;cfg.FavoriteInstance=selected<0?"":packs[selected].Id;
            Save();send(text);
        },true),8),Gap(ActionButton("Закрыть",Dismiss),8)),0,16));
        void ShowPreview(PlayerCard card)
        {
            cfg.PlayerBio=status.Text;cfg.ProfileScene=background;cfg.FavoriteInstance=selected<0?"":packs[selected].Id;
            PlayerPanel(social?.Login??"Я",card,()=>EditPlayerCard(send,seconds));
        }
    }
}