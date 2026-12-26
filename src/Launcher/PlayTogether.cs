using System.IO;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static int PairRank(Pack pack){
        try{
            ValidateFolder(pack);
            return LanSupport.Check(pack.Folder)?2:1;
        }catch{return 0;}
    }
    Pack? SuggestedWorld()=>cfg.Packs.Where(SteamPack)
        .Select(p=>(p,rank:PairRank(p))).Where(x=>x.rank>0)
        .OrderByDescending(x=>x.p.Id==cfg.Active&&!x.p.Standalone)
        .ThenByDescending(x=>x.rank).ThenByDescending(x=>!x.p.Standalone)
        .Select(x=>x.p).FirstOrDefault();

    Pack CreatePairWorld(){
        var id=Guid.NewGuid().ToString("N");
        string title="Игра вдвоём";
        for(int i=2;cfg.Packs.Any(x=>x.Name==title);i++)title="Игра вдвоём "+i;
        var pack=new Pack(title,"1.12.2",Instance(cfg.Folder,id),"",false,id,"forge","14.23.5.2859");
        ValidateFolder(pack);Directory.CreateDirectory(pack.Folder);
        cfg.Packs.Add(pack);SelectPack(pack);
        return pack;
    }

    void PlayTogether(Pack? choice=null){
        var pack=running?cfg.Packs.FirstOrDefault(x=>x.Id==playingPack):choice??SuggestedWorld();
        if(pack!=null&&!SteamPack(pack)){Together(pack);return;}
        var d=Dialog("Играть с другом",800);
        var ready=pack!=null&&PairRank(pack)==2;
        d.Children.Add(Text("1.12.2   /   Forge   /   "+(pack?.Name??"Новая сборка"),16,accent));
        d.Children.Add(Gap(Explain(ready?"LAN Server Properties установлен. Можно играть.":"8to1 сам подготовит сборку и скачает LAN Server Properties 1.0 с CurseForge. У друга мод установится при принятии приглашения."),0,10));
        var state=Explain("Зайди в свой мир → "+Shortcut+" → друг → Пригласить. 8to1 откроет мир сам, без проверки ников. Приглашай только знакомых.",ink);
        d.Children.Add(Gap(state,0,14));
        var host=ActionButton(running?"Пригласить друга":"Я создаю мир",()=>{},true);
        host.Click+=async (_,_)=>{
            if(Busy){state.Text="Дождись завершения загрузки.";return;}
            if(running){
                if(!ready){state.Text="Выйди из Minecraft. Нажми «Играть с другом» ещё раз, чтобы установить мод.";return;}
                Dismiss();Go(13);return;
            }
            if(OfficialMode){ChooseMode(false);return;}
            host.IsEnabled=false;
            var owner=popup;
            try{
                var target=pack??=CreatePairWorld();
                ValidateFolder(target);
                state.Text="Проверяем и устанавливаем мод…";
                await LanSupport.Install(target.Folder,default);
                if(owner!=popup||running||Busy)return;
                SelectPack(target);
                if(!inspect&&(social?.Registered!=true||!cfg.SocialEnabled)){
                    Notice("Мод установлен","Теперь войди в «Друзья» и добавь друга. Затем нажми «Я создаю мир».",()=>Go(13));return;
                }
                if(inspect){state.Text="Мод установлен";return;}
                Dismiss();RunGame(target,true,lanHost:true);
            }catch(Exception e){state.Text=e is IOException?e.Message:"Не удалось подготовить игру. Проверь соединение и повтори попытку.";}
            finally{host.IsEnabled=true;}
        };
        d.Children.Add(Gap(Line(host,Gap(ActionButton("Меня пригласили",()=>{Dismiss();Go(13);}),8)),0,14));
        d.Children.Add(Gap(Explain("Уже есть приглашение? Открой чат друга и нажми «Принять». Друг увидит твой IP. Используй доверенную сеть.",muted),0,14));
        var row=Line(ActionButton("Выбор сборки",()=>{
            var picker=Dialog("Выбери сборку",740);
            var list=List(picker,268);
            foreach(var p in cfg.Packs)list.Children.Add(Gap(ActionButton(p.Name+"   /   "+p.Version+"   /   "+Loader(p),()=>PlayTogether(p)),0,6));
            picker.Children.Add(ActionButton("Назад",()=>PlayTogether()));
        }));
        row.Children.Add(Gap(ActionButton("Steam",()=>{try{SteamHost(pack??CreatePairWorld());}catch(Exception e){state.Text=SafeMessage(e);}}),8));
        row.Children.Add(Gap(ActionButton("Тест сети",DirectInfo),8));
        row.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
        d.Children.Add(Gap(row,0,16));
    }
}
