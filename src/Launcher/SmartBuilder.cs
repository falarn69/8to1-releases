using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    sealed record Wish(int Group,string Label,string Keywords,params string[] Projects);
    static readonly string[] Themes140=["Мир","Приключения","Строительство","Техника","Магия","Графика","Оптимизация","Удобство","Хоррор","Выживание"];
    static readonly Wish[] Wishes=[
        new(0,"Природа","природ|ландшафт|биом|горн|генерац|мир","8oi3bsk5 Terralith","Tkikq67H Regions Unexplored","HXF82T3G Biomes O’ Plenty","lWDHr9jE Tectonic"),
        new(0,"Деревни","деревн|поселен|город","DjLobEOy Towns and Towers","fgmhI8kH ChoiceTheorem’s Overhauled Village"),
        new(1,"Подземелья","данж|подземел|приключ|структур","o1C1Dkj5 YUNG’s Better Dungeons","tpehi7ww Dungeons and Taverns"),
        new(1,"Сражения","оруж|меч|бой|боев","5sy6g3kz Better Combat","bK3Ubu9p Simply Swords"),
        new(2,"Мебель","мебел|декор|интерьер","pJmCFF0p Handcrafted","ulloLmqG Another Furniture"),
        new(2,"Блоки","строит|блок","BAscRYKm Chipped","fFEIiSDQ Supplementaries"),
        new(3,"Механизмы","механ|завод|техн|автомат|индустр","LNytGWDc Create","Gov5Dboq Modern Industrialization"),
        new(4,"Магия","маги|заклин|волшеб","TKB6INcv Ars Nouveau","NkGaQMDA Wizards","s4OWxYQQ Iron’s Spells","pfjLUfGv Botania"),
        new(5,"Поддержка шейдеров","шейдер|график","YL57xq9U Iris","GchcoXML Oculus"),
        new(5,"Детали мира","анимац|текстур|красив","MPCX6s5C Not Enough Animations","1IjD5062 Continuity"),
        new(6,"Рендер","fps|фпс|оптим|слаб|лаг","AANobbMI Sodium","sk9rgfiA Embeddium"),
        new(6,"Память","памят|озу|оптим|слаб","uXXizFIs FerriteCore","nmDcB62a ModernFix"),
        new(6,"Производительность","производ|ускор|оптим","gvQqBUqZ Lithium","NNAgCjsB Entity Culling"),
        new(7,"Мини-карта","карт|навигац","1bokaNcj Xaero’s Minimap","lfHFW1mp JourneyMap"),
        new(7,"Рюкзак","рюкзак|сумк","rlloIFEV Traveler’s Backpack","TyCTlI4b Sophisticated Backpacks","I0UYcPa0 Inmis"),
        new(7,"Рецепты","рецепт|крафт","fRiHVvU7 EMI","u6dRKJwZ JEI","nfn13YXA REI"),
        new(7,"Инвентарь","инвентар|удобств|сортир","aC3cM3Vq Mouse Tweaks","O7RBXm3n Inventory Profiles Next"),
        new(8,"Хоррор","хоррор|ужас|страш|монстр","Jpqagpcb The Graveyard","p1WH6sHr From the Fog","hTju2zcV The Knocker"),
        new(8,"Звуки","звуч|звук|атмосфер","qyVF9oeo Sound Physics Remastered"),
        new(9,"Выживание","жажд|температур|реализм|выжив","ge1sOdFH Tough As Nails","qWDh3G0p Dehydration","uXhSmPjd Cold Sweat"),
        new(9,"Еда","голод|еда|ферм|готовк","R2OftAxM Farmer’s Delight","EsAfCjCV AppleSkin")
    ];
    sealed class Recipe
    {
        public string Text="", Game="1.20.1", Loader="", Excluded="", Name="";
        public int Limit=8;
        public HashSet<int> Groups=new();
    }
    sealed record Pick(Wish Wish,string Title,ModInstaller.Recommendation File);

    static List<Wish> MatchWishes(Recipe recipe)
    {
        string request=recipe.Text.ToLowerInvariant();
        var result=new List<Wish>();
        foreach(var wish in Wishes)
        {
            string terms=wish.Keywords+"|"+string.Join("|",wish.Projects.Select(x=>Regex.Escape(x.Split(' ',2)[1].ToLowerInvariant())));
            if(Regex.IsMatch(request,@"\b(?:без|не хочу|исключи)\s+(?:"+terms+")"))continue;
            if(Regex.IsMatch(request,@"\b(?:"+terms+")"))result.Add(wish);
        }
        foreach(var wish in Wishes.Where(w=>recipe.Groups.Contains(w.Group)))
            if(!result.Contains(wish)&&!Regex.IsMatch(request,@"\b(?:без|не хочу|исключи)\s+(?:"+wish.Keywords+")"))result.Add(wish);
        return result;
    }

    void SmartBuilder(Recipe? previous=null)
    {
        var recipe=previous??new Recipe();
        var body=Dialog("Собрать за меня",960);
        body.Children.Add(Explain("Пожелания   /   Например, «деревни, рюкзак и мини-карта»"));
        var request=Field(recipe.Text,"Природа, деревни, рюкзаки, мини-карта и оптимизация для слабого ПК");
        request.MaxLength=450;
        body.Children.Add(Gap(request,0,8));
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=5};
        body.Children.Add(Gap(grid,0,12));
        void Draw()
        {
            grid.Children.Clear();
            for(int i=0;i<Themes140.Length;i++)
            {
                int group=i;
                var b=ActionButton(Themes140[i],()=>{if(!recipe.Groups.Add(group))recipe.Groups.Remove(group);Draw();},recipe.Groups.Contains(i));
                b.Padding=new Thickness(5,7,5,7);
                b.ToolTip=string.Join(", ",Wishes.Where(w=>w.Group==group).Select(w=>w.Label));
                grid.Children.Add(Gap(b,0,0,6,6));
            }
        }
        Draw();
        var game=Field(recipe.Game,"Версия игры");game.Width=115;
        bool editedVersion=false;
        game.TextChanged+=(_,_)=>editedVersion=true;
        var limit=Field(recipe.Limit.ToString(),"Лимит");limit.Width=62;
        var controls=Line(Text("Версия",16,muted),Gap(game,8),Gap(Text("До",16,muted),18),Gap(limit,8),Gap(Text("модов",16,muted),8));
        var loaders=Line();
        void LoaderButtons()
        {
            loaders.Children.Clear();
            foreach(string kind in new[]{"","fabric","forge","neoforge"})
            {
                var b=ActionButton(kind==""?"Авто":LoaderName(kind),()=>{recipe.Loader=kind;LoaderButtons();},kind==recipe.Loader);
                b.Padding=new Thickness(10,6,10,6);
                loaders.Children.Add(Gap(b,7));
            }
        }
        LoaderButtons();
        controls.Children.Add(Gap(loaders,12));
        body.Children.Add(Gap(controls,0,9));
        var excluded=Field(recipe.Excluded,"Исключить моды по названию через запятую");
        excluded.Width=686;
        body.Children.Add(Gap(Line(Text("Исключить моды",16,muted),Gap(excluded,14)),0,12));
        var status=Explain("От 1 до 20 основных модов. Обязательные зависимости добавятся отдельно.");
        body.Children.Add(Gap(status,0,10));
        void Start()
        {
            recipe.Text=request.Text.Trim();
            recipe.Excluded=excluded.Text.Trim();
            recipe.Game=game.Text.Trim();
            var explicitVersion=Regex.Match(recipe.Text,@"\b\d{1,2}\.\d{1,2}(?:\.\d{1,2})?\b");
            if(explicitVersion.Success && !editedVersion && previous==null)recipe.Game=explicitVersion.Value;
            if(recipe.Loader=="")
            {
                var requested=Regex.Match(recipe.Text,@"\b(neoforge|fabric|forge)\b",RegexOptions.IgnoreCase);
                if(requested.Success)recipe.Loader=requested.Value.ToLowerInvariant();
            }
            if(!Regex.IsMatch(recipe.Game,@"^\d{1,2}\.\d{1,2}(\.\d{1,2})?$")||!int.TryParse(limit.Text,out recipe.Limit)||recipe.Limit is <1 or >20)
            {status.Text="Укажи версию вроде 1.20.1 и число модов от 1 до 20.";return;}
            if(MatchWishes(recipe).Count==0){status.Text="Не распознал пожелания. Выбери хотя бы одну тему.";return;}
            FindPicks(recipe);
        }
        body.Children.Add(Gap(Line(ActionButton("Подобрать моды",Start,true),Gap(ActionButton("Отмена",Dismiss),10)),0,15));
    }

    async void FindPicks(Recipe recipe)
    {
        var body=Dialog("Подбор   /   "+recipe.Game,760);
        var status=Explain("Проверяю загрузчики…");status.Width=538;
        body.Children.Add(Line(Sharp(Camp.Fox(true,0,2),84),Gap(status,18)));
        using var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(2));
        void StopSearch(object sender,RoutedEventArgs e)=>cancel.Cancel();
        body.Unloaded+=StopSearch;
        body.Children.Add(Gap(ActionButton("Отмена",()=>{cancel.Cancel();Dismiss();}),0,18));
        var window=popup;
        try
        {
            var wishes=MatchWishes(recipe);
            var excluded=recipe.Excluded.Split([',',';'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            string[] loaders=recipe.Loader!=""?[recipe.Loader]:wishes.Any(w=>w.Group is 3 or 4)?["forge","neoforge","fabric"]:["fabric","neoforge","forge"];
            int errors=0;
            string loader="";
            List<Pick> best=[];
            foreach(var kind in loaders)
            {
                if(!await GameEngine.SupportsAsync(recipe.Game,kind,cancel.Token))continue;
                var picks=new List<Pick>();
                foreach(var wish in wishes)
                {
                    status.Text=$"{LoaderName(kind)}   /   {wish.Label}   /   найдено {picks.Count}";
                    foreach(string project in wish.Projects.OrderByDescending(x=>recipe.Text.Contains(x.Split(' ',2)[1],StringComparison.OrdinalIgnoreCase)))
                    {
                        var parts=project.Split(' ',2);
                        if(excluded.Any(x=>parts[1].Contains(x,StringComparison.OrdinalIgnoreCase)))continue;
                        try
                        {
                            var file=await ModInstaller.Recommend(parts[0],recipe.Game,kind,cancel.Token);
                            if(file==null)continue;
                            picks.Add(new(wish,parts[1],file));
                            break;
                        }
                        catch(System.Net.Http.HttpRequestException e) when(e.Message.Contains("больше не доступен")){errors++;}
                    }
                    if(picks.Count>=recipe.Limit)break;
                }
                if(picks.Count>best.Count){best=picks;loader=kind;}
                if(best.Count==Math.Min(recipe.Limit,wishes.Count))break;
            }
            if(window!=popup)return;
            if(best.Count==0)throw new InvalidDataException("Нет подходящих файлов. Измени версию игры, загрузчик или исключения.");
            PreviewPicks(recipe,loader,best,wishes,errors);
        }
        catch(Exception e)
        {
            if(popup==window)
            {
                status.Text=e is OperationCanceledException?"Modrinth долго не отвечает. Повтори попытку.":SafeMessage(e);
                body.Children.Add(Gap(ActionButton("Изменить запрос",()=>SmartBuilder(recipe)),0,10));
            }
        }
        finally {body.Unloaded-=StopSearch;}
    }

    void PreviewPicks(Recipe recipe,string loader,List<Pick> picks,List<Wish> wishes,int errors)
    {
        var body=Dialog("Твоя сборка   /   "+LoaderName(loader)+" "+recipe.Game,960);
        var suggested="Мой мир "+recipe.Game;
        string original=suggested;
        for(int number=2;cfg.Packs.Any(p=>p.Name.Equals(suggested,StringComparison.OrdinalIgnoreCase));number++)
            suggested=original+" ("+number+")";
        var name=Field(recipe.Name==""?suggested:recipe.Name,"Название сборки");
        name.MaxLength=48;
        body.Children.Add(name);
        var estimate=Explain("");
        body.Children.Add(Gap(estimate,0,10));
        var list=List(body,226);
        var actions=Line();
        body.Children.Add(Gap(Explain("Файлы с Modrinth проверяются при загрузке. Моды выполняют код при запуске игры."),0,6));
        body.Children.Add(Gap(actions,0,8));
        int ram=RamGB, cpu=Environment.ProcessorCount;
        var gpu=GraphicsName();
        int chunks=ProfileChunks(ram,cpu,gpu);
        async void Replace(Pick original,Button button)
        {
            var window=popup;
            button.IsEnabled=false;
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                var excluded=recipe.Excluded.Split([',',';'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
                foreach(var candidate in original.Wish.Projects)
                {
                    var pair=candidate.Split(' ',2);
                    if(pair[0]==original.File.Project||excluded.Any(x=>pair[1].Contains(x,StringComparison.OrdinalIgnoreCase)))continue;
                    var alternative=await ModInstaller.Recommend(pair[0],recipe.Game,loader,timeout.Token);
                    if(window!=popup||!picks.Contains(original))return;
                    if(alternative==null)continue;
                    picks[picks.IndexOf(original)]=new(original.Wish,pair[1],alternative);
                    Draw();
                    return;
                }
                estimate.Text="Другого подходящего варианта для «"+original.Wish.Label+"» нет. Исходный мод оставлен.";
            }
            catch(Exception e){estimate.Text=SafeMessage(e);}
            finally {button.IsEnabled=true;}
        }

        void Draw()
        {
            list.Children.Clear();
            actions.Children.Clear();
            int recommended=2+(picks.Count>=8?1:0)+(picks.Any(x=>x.Wish.Group is 0 or 3 or 5)?1:0);
            estimate.Text=$"Модов  {picks.Count}   /   {picks.Sum(x=>x.File.Size)/1048576d:0.0} МБ без зависимостей   /   Оценка ОЗУ  {recommended} из {ram} ГБ\n"+
                $"CPU  {cpu} потоков   /   {gpu}   /   Ориентир  {chunks} чанков"+
                (recommended>SuggestedMemory?"   ·   Снизь нагрузку":"");
            foreach(var pick in picks)
            {
                var row=new DockPanel();
                var swap=ActionButton("Заменить",()=>{});
                swap.IsEnabled=pick.Wish.Projects.Length>1;
                swap.Click+=(_,_)=>Replace(pick,swap);
                var controls=Line(swap,Gap(ActionButton("Убрать",()=>{picks.Remove(pick);Draw();}),6));
                DockPanel.SetDock(controls,Dock.Right);
                row.Children.Add(controls);
                var info=new StackPanel();
                info.Children.Add(Text(pick.Title+"   /   "+pick.Wish.Label,16,ink));
                info.Children.Add(Text($"{pick.File.Size/1048576d:0.0} МБ   ·   зависимостей {pick.File.Dependencies}   ·   {pick.File.Filename}",14,muted));
                row.Children.Add(info);
                list.Children.Add(Gap(Box(row,10),0,0,12,6));
            }
            var missing=wishes.Except(picks.Select(x=>x.Wish)).Select(x=>x.Label);
            if(missing.Any())list.Children.Add(Explain("Вне подборки   /   "+string.Join(", ",missing)));
            if(errors>0)list.Children.Add(Explain("Часть проектов недоступна на Modrinth."));
            void Create(bool download)
            {
                if(Busy||running){Notice("Сборка занята","Заверши загрузку и закрой игру.");return;}
                string title=name.Text.Trim();
                if(title==""||cfg.Packs.Any(p=>p.Name.Equals(title,StringComparison.OrdinalIgnoreCase)))
                {estimate.Text="Введи новое название сборки.";return;}
                string id=Guid.NewGuid().ToString("N");
                var pack=new Pack(title,recipe.Game,Instance(cfg.Folder,id),$"-Xmx{Math.Min(recommended,SuggestedMemory)}G",loader=="fabric",id,loader);
                try
                {
                    ValidateFolder(pack);
                    Directory.CreateDirectory(pack.Folder);
                    var active=cfg.Active;
                    cfg.Packs.Add(pack);
                    cfg.PlannedMods[id]=picks.ToDictionary(x=>x.File.Project,x=>x.Title);
                    cfg.Active=id;
                    StatsFor(pack).Seen=new();
                    if(!TrySave()){cfg.Packs.Remove(pack);cfg.PlannedMods.Remove(id);cfg.History.Remove(id);cfg.Active=active;return;}
                    Manage(pack);
                    if(download)DownloadPlanned(pack);
                }
                catch(Exception e){Notice("Создание сборки",SafeMessage(e));}
            }
            if(picks.Count!=0)
            {
                actions.Children.Add(ActionButton("Создать и скачать моды",()=>Create(true),true));
                actions.Children.Add(Gap(ActionButton("Только создать",()=>Create(false)),8));
            }
            actions.Children.Add(Gap(ActionButton("Назад",()=>{recipe.Name=name.Text;SmartBuilder(recipe);}),8));
            actions.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
        }
        Draw();
    }
}