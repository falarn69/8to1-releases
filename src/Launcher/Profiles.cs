using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Path = System.IO.Path;

namespace LauncherLab;

public partial class MainWindow
{
    static string DefaultLibrary => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "8to1", "Library");
    Pack? ActivePack => cfg.Packs.FirstOrDefault(p => p.Id == cfg.Active) ?? cfg.Packs.FirstOrDefault();
    static string Loader(Pack p) => LoaderName(p.Kind);
    static string LoaderName(string kind) => kind switch { "forge" => "Forge", "neoforge" => "NeoForge", "fabric" => "Fabric", _ => "Vanilla" };
    static string Library(Pack p) => Directory.GetParent(p.Folder)!.Parent!.FullName;
    static bool Official(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir) || !Path.IsPathFullyQualified(dir) || dir.StartsWith(@"\\") || dir.StartsWith("//"))
            return true;
        return Path.GetFullPath(dir).Split(Path.DirectorySeparatorChar).Any(d => d.TrimEnd(' ', '.').Equals(".minecraft", StringComparison.OrdinalIgnoreCase));
    }
    static string Instance(string root, string id) => Path.Combine(root, "instances", id);
    static void ValidateFolder(Pack p)
    {
        if (!Guid.TryParseExact(p.Id, "N", out _) || Official(p.Folder) || !String.Equals(Path.GetFullPath(p.Folder), Instance(Library(p), p.Id), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Папка не принадлежит сборке 8to1. Создай новый профиль.");
        for (var d = new DirectoryInfo(p.Folder); d != null; d = d.Parent)
            if (d.Exists && d.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Выбери обычную локальную папку без ссылок.");
    }
    void PrepareProfiles()
    {
        if (Official(cfg.Folder))
            cfg.Folder = DefaultLibrary;
        // The 0.4 profiles contain metadata only. Never read or move files from their old game directories.
        for (int i = 0; i < cfg.Packs.Count; i++)
        {
            var p = cfg.Packs[i];
            // These legacy builds have no supported loader here. Preserve user names and folders.
            if (GameEngine.IsHistorical(p.Version) && (p.Fabric || p.Kind != "vanilla" || !string.IsNullOrEmpty(p.LoaderVersion)))
            {
                var name = p.Name == "Fabric " + p.Version || p.Name == LoaderName(p.Kind) + " " + p.Version
                    ? "Vanilla " + p.Version : p.Name;
                cfg.Packs[i] = p = p with { Name = name, ModLoader = "vanilla", Fabric = false, LoaderVersion = "" };
            }
            if (string.IsNullOrEmpty(p.Id))
            {
                var id = Guid.NewGuid().ToString("N");
                cfg.Packs[i] = p with
                {
                    Folder = Instance(cfg.Folder, id),
                    Id = id
                };
            }
        }
        cfg.Active = ActivePack?.Id ?? "";
    }
    static bool Installed(Pack p)
    {
        try
        {
            ValidateFolder(p);
            return GameEngine.IsInstalled(Library(p), p.Folder, p.Version, p.Kind);
        }
        catch { return false; }
    }
    void SelectPack(Pack p)
    {
        cfg.Active = p.Id;
        Save();
    }
    void OpenFolder(Pack p)
    {
        try
        {
            ValidateFolder(p);
            Directory.CreateDirectory(p.Folder);
            Process.Start(new ProcessStartInfo(p.Folder) { UseShellExecute = true });
        }
        catch (Exception e) { Notice("Папка сборки", SafeMessage(e)); }
    }
    void Packs()
    {
        var s=Screen("Мои сборки",LibraryNav(3));
        var top=Line(ActionButton("Создать сборку",()=>StartPack(),true),
            Gap(ActionButton("Сборки Modrinth",()=>CatalogFor("modpack")),8),
            Gap(ActionButton("Импорт .mrpack",ImportFile),8));
        top.Children.Add(Gap(ActionButton("Собрать за меня",()=>SmartBuilder(),true),8));
        s.Children.Add(top);
        top=Gap(Line(),0,10);
        var query=Field(route.Query,"Поиск по названию или версии");query.Width=330;
        top.Children.Add(Gap(Text("Поиск",15,muted),0,0,10));top.Children.Add(query);top.Children.Add(Gap(ActionButton("Архив",ArchivedProfiles),12));
        s.Children.Add(top);
        s.Children.Add(Gap(Text("У каждой сборки свои моды и миры. Нажми «Открыть», чтобы изменить состав сборки.",16,muted),0,15,0,16));
        var list=List(s,320);
        void Draw()
        {
            list.Children.Clear();
            (list.Parent as ScrollViewer)?.ScrollToTop();
            var shown=cfg.Packs.Where(p=>!p.Standalone && (p.Name+" "+Loader(p)+" "+p.Version).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p=>p.Id==cfg.Active).ToArray();
            if(shown.Length==0)
            {
                if(cfg.Packs.Any(x=>!x.Standalone)){list.Children.Add(Explain("По этому запросу сборок нет."));return;}
                list.Children.Add(Item("grass","Собрать свою","Введи название, выбери Minecraft и загрузчик, затем добавь моды.","Создать сборку",()=>StartPack()));
                list.Children.Add(Item("chest","Найти готовую сборку","Посмотри готовые подборки модов на Modrinth.","В каталог",()=>CatalogFor("modpack")));
                list.Children.Add(Item("crystal","Открыть файл друга","Выбери архив сборки с расширением .mrpack.","Импорт",ImportFile));
            }
            foreach(var pair in shown.Chunk(2))
            {
                var row=new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition());
                for(int i=0;i<pair.Length;i++)
                {
                    var card=Gap(PackTile(pair[i]),i*7,0,(1-i)*7,14);
                    Grid.SetColumn(card,i);row.Children.Add(card);
                }
                list.Children.Add(row);
            }
        }
        query.TextChanged+=(_,_)=>{route.Query=query.Text;Draw();};Draw();
    }

    void Manage(Pack p)
    {
        if(route.PageId!=9||route.Id!=p.Id)RecordRoute(new Route(9,p.Id,p.Kind=="vanilla"?"resourcepacks":"mods"));
        Dismiss();
        refreshCatalog=null;
        refreshJobs=null;
        current = 3;
        generation++;
        Page.Children.Clear();
        Transition(Page,7);
        Chrome();
        var options=Line(ActionButton(p.Standalone?"Все версии":"Все сборки",()=>Go(p.Standalone?1:3)));
        if(p.ModrinthProject is {Length:>0} project)options.Children.Add(Gap(ActionButton("Выпуски",()=>BrowsePacks(project,p.Name)),8));
        options.Children.Add(Gap(ActionButton("Оптимизация",()=>Performance(p)),8));
        options.Children.Add(Gap(ActionButton("Управление",()=>PackOptions(p)),8));
        var s=Screen(p.Standalone?"Версия игры":"Сборка",options);
        var header=new StackPanel();
        var caption=new DockPanel();
        var stats=Text("",14,muted);
        DockPanel.SetDock(stats,Dock.Right);caption.Children.Add(stats);DescribePack(p,stats);
        caption.Children.Add(Gap(Sprite(PackIcon(p),38),0,0,13));
        var heading=Type(p.Name,24);heading.ToolTip=p.Name;
        caption.Children.Add(heading);header.Children.Add(caption);
        var ready = Installed(p);
        string loaderBuild = p.LoaderVersion;
        try { if (ready) loaderBuild = GameEngine.Pinned(p); } catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { loaderBuild = ""; }
        header.Children.Add(Gap(Text(p.Version + "   /   " + Loader(p) + (loaderBuild.Length > 0 ? " " + loaderBuild : "") + "   /   " + (ready ? "Установлена" : "Игра не скачана"), 16, muted), 0, 5, 0, 18));
        var primary = ActionButton(ready ? "Играть" : "Скачать игру", () =>
        {
            if (OfficialMode && ready)
            {
                ChooseMode(false);
                return;
            }
            RunGame(p, ready);
        }, true);
        bool historical = GameEngine.IsHistorical(p.Version);
        var actions = Line(primary, Gap(ActionButton(ActivePack == p ? "На главную" : "Выбрать", () => { SelectPack(p); Go(0); }), 8));
        actions.Children.Add(Gap(ActionButton("Папка", () => OpenFolder(p)), 8));
        if (ready)
            actions.Children.Add(Gap(ActionButton("Проверить файлы", () => RunGame(p, false)), 8));
        actions.Children.Add(Gap(ActionButton("С другом",()=>Together(p)),8));
        if(!p.Standalone&&!historical)
        {
            var badge=ActionButton("Диагностика",()=>Diagnose(p));
            actions.Children.Add(Gap(badge,8));
            HealthBadge(p,badge);
        }
        header.Children.Add(actions);
        s.Children.Add(Box(header, 20));
        if (historical)
        {
            var classic = new StackPanel();
            classic.Children.Add(Type("Классическая версия", 24));
            classic.Children.Add(Gap(Explain("Для " + p.Version + " в 8to1 доступна только Vanilla. Загрузчики модов и шейдеры этой версии не поддерживаются."), 0, 10));
            s.Children.Add(Gap(Box(classic), 0, 18));
            return;
        }
        if(p.Standalone)
        {
            s.Children.Add(Gap(Item("chest","Создать сборку на этой версии","Отдельная папка для модов и миров. Файлы игры останутся общими.","Создать сборку",()=>NewInstance(p.Version,p.Kind)),0,20));
            return;
        }
        var menu = Gap(Line(), 0, 17, 0, 10);
        s.Children.Add(menu);
        var items = List(s, 201);
        static string ContentKind(string key)=>key switch{"mods"=>"mod","shaderpacks"=>"shader","datapacks"=>"datapack",_=>"resourcepack"};
        void Files(string key)
        {
            route.Kind=key;
            menu.Children.Clear();
            items.Children.Clear();
            foreach (var pair in new[] { ("mods", "Моды"), ("shaderpacks", "Шейдеры"), ("resourcepacks", "Ресурспаки"),("datapacks","Датапаки") })
            {
                menu.Children.Add(Gap(ActionButton(pair.Item2, () => Files(pair.Item1), pair.Item1 == key), 0, 0, 8));
            }
            bool supported=key switch{"mods"=>p.Kind!="vanilla","shaderpacks"=>p.Kind is "fabric" or "neoforge",_=>true};
            if(supported)menu.Children.Add(Gap(ActionButton("+ Добавить",()=>CatalogFor(ContentKind(key),p),true),0,0,8));
            if(key=="datapacks")
            {
                try
                {
                    ValidateFolder(p);
                    var saves=Path.Combine(p.Folder,"saves");PackArchive.PlainDirectory(saves);
                    if(Directory.Exists(saves))foreach(var world in Directory.EnumerateDirectories(saves))
                    {
                        if(File.GetAttributes(world).HasFlag(FileAttributes.ReparsePoint)||!File.Exists(Path.Combine(world,"level.dat")))continue;
                        var folder=Path.Combine(world,"datapacks");
                        PackArchive.PlainDirectory(folder);
                        var count=Directory.Exists(folder)?Directory.EnumerateFileSystemEntries(folder).Count():0;
                        items.Children.Add(Item("grass",Path.GetFileName(world),"Датапаков  "+count,"Открыть мир",()=>Process.Start(new ProcessStartInfo(world){UseShellExecute=true})));
                    }
                    if(items.Children.Count==0)items.Children.Add(Explain("Сначала создай мир и выйди из игры. Затем выбери датапак для этого мира."));
                }
                catch(Exception ex){items.Children.Add(Explain(SafeMessage(ex)));}
                return;
            }
            if(key=="mods")PlannedRows(items,p);
            if (key == "mods" && p.Kind != "vanilla")
                menu.Children.Add(ActionButton("Проверить", () =>
                {
                    if (!cfg.Projects.TryGetValue(p.Id, out var ids) || ids.Count == 0)
                    {
                        Notice("Проверка обновлений", "Проверяются моды, установленные через 8to1 начиная с версии 0.6. Добавь их из каталога."); return;
                    }
                    Work("Обновления  /  " + p.Name, (progress, ct) =>
                    {
                        ValidateFolder(p);
                        return Task.Run(() => ModInstaller.Updates(p.Folder, p.Version, p.Kind, ids.ToArray(), progress, ct), ct);
                    });
                }));
            if (key == "mods" && p.Kind != "vanilla")
                menu.Children.Add(Gap(ActionButton("Обновить", () => UpdateMods(p)), 8));
            try
            {
                ValidateFolder(p);
                var dir = Path.Combine(p.Folder, key);
                var loaded = key == "shaderpacks" ? ShaderConfig.Current(p.Folder) : "";
                if (Directory.Exists(dir) && !File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))
                {
                    foreach (var f in Directory.EnumerateFiles(dir).Where(x => key == "mods" ? Regex.IsMatch(x, @"\.jar(\.disabled)?$", RegexOptions.IgnoreCase) : x.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)).Order())
                    {
                        var name = Path.GetFileName(f);
                        bool active = key == "mods" ? !name.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) : loaded == name;
                        if (key == "mods" && !active)
                            name = name[..^9];
                        items.Children.Add(Item(key == "mods" ? "crystal" : "grass", name, (new FileInfo(f).Length / 1048576d).ToString("0.00") + " МБ", key == "mods" ? (active ? "Включён" : "Выключен") : key != "resourcepacks" ? (active ? "Отключить" : "Включить") : "Открыть папку", () =>
                        {
                            if (key == "resourcepacks")
                            {
                                OpenFolder(p);
                                return;
                            }
                            if (running || Busy)
                            {
                                Notice("Сборка занята", "Дождись завершения загрузок и закрой игру перед изменением дополнений.");
                                return;
                            }
                            if (key == "mods")
                            {
                                void Toggle()
                                {
                                    try
                                    {
                                        ValidateFolder(p);
                                        if (File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint) || File.GetAttributes(f).HasFlag(FileAttributes.ReparsePoint))
                                            throw new IOException("Ссылка вместо файла мода.");
                                        File.Move(f, active ? f + ".disabled" : f[..^9], false);
                                        Dismiss();
                                        Manage(p);
                                    }
                                    catch (Exception e) { Notice("Мод не изменён", SafeMessage(e)); }
                                }
                                var confirmation = Dialog("Управление модом");
                                confirmation.Children.Add(Explain(name + "\n\nУдалённый файл попадёт в папку .8to1-removed внутри сборки. Другие моды могут зависеть от него."));
                                confirmation.Children.Add(Gap(Line(ActionButton(active ? "Отключить" : "Включить", Toggle, true),
                                    Gap(ActionButton("Удалить", () => { try { ArchiveMod(p, f); Manage(p); } catch (Exception ex) { Notice("Мод не удалён", SafeMessage(ex)); } }), 8),
                                    Gap(ActionButton("Отмена", Dismiss), 8)), 0, 18));
                                return;
                            }
                            try
                            {
                                ShaderConfig.Select(p.Folder, active ? "" : name);
                                Files(key);
                            }
                            catch (Exception e) { Notice("Настройки Iris", SafeMessage(e)); }
                        }));
                    }
                }
                if (items.Children.Count == 0)
                    {
                        var message=key=="mods"?"Модов пока нет. Нажми «+ Добавить» и выбери мод.":key=="shaderpacks"?"Здесь появятся установленные шейдеры.":"Здесь появятся установленные ресурспаки.";
                        if(!supported)message=key=="shaderpacks"?"Для автоматической установки шейдеров через Iris нужна сборка Fabric или NeoForge.":"Для модов создай сборку с Fabric, Forge или NeoForge.";
                        items.Children.Add(Gap(Explain(message,muted),0,8));
                        if(!supported)items.Children.Add(Gap(ActionButton("Создать сборку",()=>StartPack()),0,12));
                    }
            }
            catch (Exception e) { items.Children.Add(Explain(SafeMessage(e))); }
        }
        Files(route.Kind);
    }

    void Edit(Pack p, int index = -1, bool separate = false,bool restoring=false)
    {
        if(!restoring)RecordRoute(new Route(10,index<0?"":p.Id,draft:p,separate:separate));
        var state=route;
        bool wizard=index<0 && !p.Standalone && past.LastOrDefault()?.PageId==12;
        Dismiss();
        refreshCatalog=null;
        refreshJobs=null;
        current = 3;
        generation++;
        Page.Children.Clear();
        Transition(Page,7);
        Chrome();
        var s=Screen(index>=0?"Настройки":p.Standalone?"Установка версии":wizard?"3   /   Загрузчик":"Новая сборка",
            ActionButton(wizard?"К выбору версии":index<0?"К версиям":"К сборке",()=>{if(wizard)Step(false);else if(index<0)Go(1);else Manage(cfg.Packs[index]);}));
        var body = new StackPanel();
        s.Children.Add(Box(body, 22));
        body.Children.Add(Text("Minecraft "+p.Version+(p.Standalone?"   /   Отдельная установка":"   /   Название сборки"),16,muted));
        var name = Field(p.Name, "Название сборки");
        name.MaxLength = 50;
        if(!p.Standalone)body.Children.Add(Gap(name,0,10,0,16));else body.Children.Add(Gap(Explain("Для модов и отдельных миров используй раздел «Мои сборки».",muted),0,12,0,18));
        bool historical = GameEngine.IsHistorical(p.Version);
        string loader = historical ? "vanilla" : p.Kind;
        var types = Line();
        string build=p.LoaderVersion;
        body.Children.Add(types);
        var info = Gap(Explain(""), 0, 9, 0, 15);
        body.Children.Add(info);
        void Choose(string selected)
        {
            if (index < 0 && p.Standalone && (name.Text == "Java " + p.Version || name.Text == LoaderName(loader) + " " + p.Version))
                name.Text = LoaderName(selected) + " " + p.Version;
            if (loader != selected) build = "";
            loader = selected;
            state.Draft=p with{Name=name.Text,ModLoader=loader,Fabric=loader=="fabric",LoaderVersion=build,Args=state.Draft!.Args};
            types.Children.Clear();
            foreach (var option in new[] { "vanilla", "fabric", "forge", "neoforge" })
            {
                if (!GameEngine.Supports(p.Version, option) && option != loader) continue;
                var b = ActionButton(LoaderName(option), () => Choose(option), loader == option);
                b.IsEnabled = (index < 0 || loader == option) && GameEngine.Supports(p.Version, option);
                types.Children.Add(Gap(b, 0, 0, 9));
            }
            if (loader is "forge" or "neoforge" or "fabric")
            {
                var builds = GameEngine.LoaderChoices(p.Version, loader);
                if (index < 0 && builds.Length > 0)
                {
                    if (!builds.Contains(build)) build = builds[0];
                    state.Draft=state.Draft with{LoaderVersion=build};
                    var choice=ActionButton("Все версии  ("+builds.Length+")",()=>PickLoader(p.Version,loader,build,id=>{build=id;Choose(loader);}));
                    types.Children.Add(Gap(choice,5));
                }
                var active = build.Length > 0 ? build : index<0?builds.FirstOrDefault():"Авто";
                info.Text = LoaderName(loader) + " " + active + (active?.EndsWith("-beta") == true
                    ? " — бета-версия. Возможны ошибки и несовместимость модов."
                    : (loader=="forge" && active?.Split('-')[0]==GameEngine.Recommended(p.Version)?"   /   Рекомендуемая":"")+"   /   Для Minecraft "+p.Version);
                return;
            }
            info.Text = loader switch
            {
                "vanilla" when historical => "Для этой версии доступна только Vanilla.",
                "vanilla" => "Обычная игра без загрузчика модов.",
                "fabric" => "Моды Fabric и шейдеры через Iris.",
                _ => "Официальный установщик " + LoaderName(loader) + " загрузится и запустится через Java в папке 8to1."
            };
        }
        Choose(loader);
        if (index < 0 && !historical && !GameEngine.Supports(p.Version, "fabric"))
            _ = CheckNewFabricVersion();
        async Task CheckNewFabricVersion()
        {
            int page = generation;
            if (await GameEngine.SupportsAsync(p.Version, "fabric", default) && generation == page)
                Choose(loader);
        }
        body.Children.Add(Text("Память Java · например -Xmx4G", 16, muted));
        var args = Field(p.Args, "Память Java");
        args.Tag = "Автоматически";
        name.TextChanged+=(_,_)=>state.Draft=state.Draft! with{Name=name.Text};
        args.TextChanged+=(_,_)=>state.Draft=state.Draft! with{Args=args.Text};
        var memory = new DockPanel();
        var suggest = Gap(ActionButton($"Подобрать  /  {SuggestedMemory} ГБ", () => args.Text = $"-Xmx{SuggestedMemory}G"), 10);
        DockPanel.SetDock(suggest, Dock.Right);
        memory.Children.Add(suggest);
        memory.Children.Add(args);
        body.Children.Add(Gap(memory, 0, 6, 0, 14));
        if (index < 0 && File.Exists(Path.Combine(cfg.Folder, "versions", p.Version, p.Version + ".jar")))
        {
            body.Children.Add(Text("Файлы игры уже в кэше. Недостающие файлы загрузятся отдельно.", 16, muted));
        }
        var path = Text(index < 0 ? cfg.Folder : p.Folder, 16, muted);
        path.ToolTip = path.Text;
        body.Children.Add(path);
        var error = Gap(Text("", 16, ink), 0, 12, 0, 10);
        body.Children.Add(error);
        void Commit(bool install)
        {
            if (!GameEngine.Supports(p.Version, loader)) { error.Text = "Загрузчик недоступен для этой версии игры."; return; }
            if (index >= 0 && Busy) { error.Text = "Дождись завершения загрузок."; return; }
            if (name.Text.Trim().Length == 0)
            {
                error.Text = "Введи название сборки.";
                return;
            }
            try
            {
                GameEngine.Memory(args.Text.Trim());
            }
            catch (Exception) { error.Text = "Проверь память Java, например -Xmx4G."; return; }
            if(index<0 && p.Standalone && Matches(p.Version,loader).Length>0)
            {
                var confirm=Dialog("Такая версия уже есть");
                confirm.Children.Add(Explain(LoaderName(loader)+" "+p.Version+" уже есть в библиотеке. Можно открыть её или создать отдельную сборку со своими мирами и модами."));
                confirm.Children.Add(Gap(Line(ActionButton("Открыть",()=>{Dismiss();OpenVersion(p.Version,loader);},true),
                    Gap(ActionButton("Отмена",Dismiss),8)),0,15));
                return;
            }
            if((index<0 || name.Text.Trim()!=p.Name) && cfg.Packs.Any(x=>x.Standalone==p.Standalone && x.Id!=p.Id && x.Name.Equals(name.Text.Trim(),StringComparison.OrdinalIgnoreCase)))
            {
                error.Text="Это название уже занято. Введи другое имя сборки.";return;
            }
            string id = index < 0 ? Guid.NewGuid().ToString("N") : p.Id;
            string folder = index < 0 ? Instance(cfg.Folder, id) : p.Folder;
            var next = new Pack(p.Standalone?LoaderName(loader)+" "+p.Version:name.Text.Trim(), p.Version, folder, args.Text.Trim(), loader == "fabric", id, loader, loader == "vanilla" ? "" : build) { ArchiveDigest=p.ArchiveDigest,ModrinthProject=p.ModrinthProject,Standalone=p.Standalone };
            try
            {
                ValidateFolder(next);
                Directory.CreateDirectory(folder);
            }
            catch (Exception e) { error.Text = SafeMessage(e); return; }
            if (index < 0)
                cfg.Packs.Add(next);
            else
                cfg.Packs[index] = next;
            SelectPack(next);
            FinishEditor();
            Manage(next);
            if (install)
                RunGame(next, false);
        }
        var buttons = Line();
        body.Children.Add(buttons);
        if(index<0 && !p.Standalone)
        {
            buttons.Children.Add(ActionButton("Создать сборку",()=>Commit(false),true));
            buttons.Children.Add(Gap(ActionButton("Создать и скачать игру",()=>Commit(true)),10));
        }
        else buttons.Children.Add(ActionButton(index<0?"Скачать и установить":"Сохранить",()=>Commit(index<0),true));
    }
}

