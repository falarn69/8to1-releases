using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.Json;
using System.Windows.Media.Imaging;
using System.IO;
namespace LauncherLab;

public partial class MainWindow
{
    List<(string id, string type, string date)> versions = new();
    StackPanel List(StackPanel parent, int height)
    {
        var items = new StackPanel();
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = height, Content = items, CanContentScroll = false };
        scroll.PreviewMouseWheel += (_, e) => { scroll.ScrollToVerticalOffset(scroll.VerticalOffset - e.Delta * .76); e.Handled = true; };
        parent.Children.Add(scroll);
        return items;
    }
    async void LoadIcon(Image target, Uri uri, int page, UIElement placeholder)
    {
        try
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode || page != generation || response.Content.Headers.ContentLength is > 650000)
                return;
            await response.Content.LoadIntoBufferAsync(650000);
            using var stream = new MemoryStream(await response.Content.ReadAsByteArrayAsync());
            if (page != generation)
                return;
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.DecodePixelWidth = 72;
            img.DecodePixelHeight = 72;
            img.StreamSource = stream;
            img.EndInit();
            img.Freeze();
            target.Source = img;
            placeholder.Visibility = Visibility.Hidden;
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(target, System.Windows.Media.BitmapScalingMode.HighQuality);
        }
        catch (Exception) { /* Keep our local sprite when a preview is unavailable. */ }
    }
    Button Item(string sprite, string title, string details, string action, Action fn, string? preview = null)
    {
        var d = new DockPanel { Margin = new Thickness(15, 9, 22, 9) };
        if (sprite == "crystal")
        {
            var frame = new Grid { Width = 44, Height = 44 };
            string[] swatches = { "FA9668", "7BDCD0", "8FB0F8", "E9A9C6", "FFC660", "99D97F" };
            var letter = Type(title.Length > 0 ? title.Substring(0, 1).ToUpperInvariant() : "?", 30, C("151C30"));
            letter.HorizontalAlignment = HorizontalAlignment.Center;
            var fallback = new Border { Child = letter, CornerRadius = new CornerRadius(0), Background = C(swatches[title.Sum(c => (int)c) % swatches.Length]) };
            var icon = new Image();
            frame.Children.Add(fallback);
            frame.Children.Add(icon);
            d.Children.Add(Gap(frame, 2, 0, 18));
            if (!cfg.Lite && Uri.TryCreate(preview, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.IsDefaultPort && uri.Host == "cdn.modrinth.com")
                LoadIcon(icon, uri, generation, fallback);
        }
        else
            d.Children.Add(Gap(Sprite(sprite, 48), 0, 0, 16));
        var end = Line(Text(action, 15, ink, true), Gap(Mark("right", muted, 1), 16));
        DockPanel.SetDock(end, Dock.Right);
        d.Children.Add(end);
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 24, 0) };
        var itemTitle = Text(title, 17, ink, true);
        if (sprite == "crystal")
        {
            itemTitle.TextWrapping = TextWrapping.Wrap;
            itemTitle.MaxHeight = 44;
        }
        col.Children.Add(itemTitle);
        col.Children.Add(Gap(Text(details, 14, muted), 0, 3));
        d.Children.Add(col);
        var b = ButtonFor(d, fn, title + " · " + action, panel);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.ToolTip = sprite == "crystal" ? title : details;
        b.Height = 72;
        return Gap(b, 0, 0, 0, 8);
    }
    void Failure(StackPanel target, Action retry)
    {
        target.Children.Clear();
        target.Children.Add(Gap(Line(Text("Не удалось загрузить каталог. Проверь подключение.", 16, muted), Gap(ActionButton("Повторить", retry), 18)), 0, 20));
    }
    Task? manifestFetch;
    async Task FetchVersions()
    {
        if (versions.Count != 0)
            return;
        if (manifestFetch == null || manifestFetch.IsCompleted)
            manifestFetch = Fetch();
        await manifestFetch;
        async Task Fetch()
        {
            using var data = JsonDocument.Parse(await http.GetStringAsync("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json"));
            versions = data.RootElement.GetProperty("versions").EnumerateArray().Select(x => (x.GetProperty("id").ToString(), x.GetProperty("type").ToString(), x.GetProperty("releaseTime").GetDateTimeOffset().ToString("dd.MM.yyyy"))).ToList();
        }
    }
    async void Versions()
    {
        int request = generation;
        var state=route;
        bool wizard=state.PageId==12;
        var q = Field(state.Query, "Поиск по номеру версии");
        var s=Screen(wizard?"2   /   Версия игры":"Версии игры",wizard?ActionButton("К названию",()=>Step(false)):LibraryNav(1));
        var columns=new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(290)});
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        s.Children.Add(columns);
        var sidebar=new StackPanel();
        var box=Box(sidebar,17);box.Height=463;box.VerticalAlignment=VerticalAlignment.Top;
        columns.Children.Add(box);
        sidebar.Children.Add(Text("Поиск по номеру",16,muted));
        sidebar.Children.Add(Gap(q,0,9,0,12));
        if(!wizard && cfg.Packs.Any(x=>x.Standalone))
        {
            var local=ActionButton("Мои версии  ("+cfg.Packs.Count(x=>x.Standalone)+")",()=>
            {
                var body=Dialog("Мои версии",740);
                var installed=List(body,310);
                foreach(var p in cfg.Packs.Where(x=>x.Standalone).OrderByDescending(x=>x.Id==cfg.Active))
                    installed.Children.Add(Item(PackIcon(p),p.Version+"  /  "+Loader(p),Installed(p)?"Игра установлена":"Загрузка не завершена","Открыть",()=>Manage(p)));
                body.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,12));
            });
            sidebar.Children.Add(Gap(local,0,0,0,10));
        }
        var filter=new StackPanel();
        sidebar.Children.Add(filter);
        var right=Gap(new StackPanel(),18);
        Grid.SetColumn(right,1);columns.Children.Add(right);
        var summary=Text("",16,muted);
        right.Children.Add(Gap(summary,0,1,0,13));
        var list=List(right,430);
        string selected=state.Channel,platform=wizard?"vanilla":state.Platform;
        void Render()
        {
            state.Query=q.Text;state.Channel=selected;if(!wizard)state.Platform=platform;
            filter.Children.Clear();list.Children.Clear();
            (list.Parent as ScrollViewer)?.ScrollToTop();
            filter.Children.Add(Text("Выпуск",16,muted));
            var types=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            filter.Children.Add(Gap(types,0,9,0,12));
            foreach(var (label,value) in new[]{("Релизы","release"),("Снапшоты","snapshot"),("Бета","old_beta"),("Альфа","old_alpha")})
            {
                var b=ActionButton(label,()=>{selected=value;platform="vanilla";Render();},selected==value);
                b.Padding=new Thickness(4);
                types.Children.Add(Gap(b,0,0,5,6));
            }
            if(wizard)
            {
                filter.Children.Add(Text("Сборка",16,muted));
                filter.Children.Add(Gap(Explain(state.Kind,ink),0,8,0,14));
                filter.Children.Add(Explain(selected.StartsWith("old")?"Для классических версий доступна только Vanilla.":"На следующем шаге выбери загрузчик для модов или Vanilla.",muted));
            }
            else
            {
            filter.Children.Add(Text("Загрузчик",16,muted));
            var loaders=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            filter.Children.Add(Gap(loaders,0,9,0,12));
            foreach(var kind in selected=="release"?new[]{"vanilla","fabric","forge","neoforge"}:selected=="snapshot"?new[]{"vanilla","fabric"}:new[]{"vanilla"})
            {
                var b=ActionButton(LoaderName(kind),()=>{platform=kind;Render();},platform==kind);
                b.Padding=new Thickness(4);
                loaders.Children.Add(Gap(b,0,0,5,6));
            }
            if(!cfg.Packs.Any(x=>x.Standalone))filter.Children.Add(Explain(selected.StartsWith("old")?"Классические версии доступны без модов.":"Vanilla — без модов.",muted));
            }
            var matches = versions.Where(v => v.type == selected && GameEngine.Supports(v.id, platform) && v.id.Contains(q.Text.Trim(), StringComparison.OrdinalIgnoreCase)).OrderByDescending(v=>v.id.Equals(q.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
            summary.Text=(wizard?"Minecraft":LoaderName(platform))+"   /   Найдено версий  "+matches.Count;
            int offset = 0;
            void Append()
            {
                if (offset > 0)
                    list.Children.RemoveAt(list.Children.Count - 1);
                foreach (var v in matches.Skip(offset).Take(25))
                {
                    list.Children.Add(VersionRow(v.id,v.date,platform));
                }
                offset += 25;
                if (offset < matches.Count)
                    list.Children.Add(ActionButton("Показать ещё", Append));
            }
            Append();
            if (matches.Count == 0)
                list.Children.Add(Text("Попробуй другой номер или тип версии.", 16, muted));
        }
        list.Children.Add(Text("Получаем список версий Mojang…", 16, muted));
        try
        {
            var refresh = GameEngine.RefreshLoaders();
            await FetchVersions();
            if (request != generation)
                return;
            q.TextChanged += (_, _) => { Render(); };
            Render();
            await refresh;
            if (request == generation && platform != "vanilla") Render();
        }
        catch (Exception) { if(request==generation)Failure(list, () => Go(state.PageId)); }
    }
    Action? refreshCatalog;
    void Mods(bool favorites = false)
    {
        var s=Screen(favorites?"Избранное":"Каталог",LibraryNav(favorites?6:2));
        var state=route;
        var q = Field(state.Query, "Найти в каталоге");
        var target=cfg.Packs.FirstOrDefault(x=>!x.Standalone && x.Id==state.Id);
        var installed=new HashSet<string>();
        void ReadInstalled()
        {
            installed.Clear();
            if(target==null)return;
            try
            {
                ValidateFolder(target);
                foreach(var file in ContentFiles.Read(target.Folder))
                {
                    if(file.Project!="" && File.Exists(PackArchive.Safe(target.Folder,file.path)))installed.Add(file.Project);
                }
            }
            catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException){}
        }
        ReadInstalled();
        if(target!=null && state.Platform!=target.Kind+"/"+target.Version)
        {
            state.Platform=target.Kind+"/"+target.Version;
            state.Cached.Clear();state.SelectedProject="";state.Offset=0;state.Scroll=0;
        }
        var row=Line(Mark("search",muted),Gap(q,12,0,8));
        q.Width=target == null ? 246 : 208;
        s.Children.Add(Gap(row,0,0,0,12));
        var categories=Line();
        s.Children.Add(Gap(categories,0,0,0,12));
        string selected=state.Kind;
        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(462) });
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        s.Children.Add(columns);
        var left = new StackPanel();
        columns.Children.Add(left);
        var results = List(left, 294);
        var scroll=(ScrollViewer)results.Parent;
        var pager=Line();
        left.Children.Add(Gap(pager,0,9));
        var info = new StackPanel();
        var inspector = Gap(Box(info, 20), 16);
        Grid.SetColumn(inspector, 1);
        columns.Children.Add(inspector);
        int seq = 0, request = generation;
        var quickButtons=new Dictionary<string,Button>();
        void Detail(JsonElement project, string kind)
        {
            info.Children.Clear();
            string title = project.GetProperty("title").ToString();
            string author = project.GetProperty("author").ToString();
            string slug = Uri.EscapeDataString(project.GetProperty("slug").ToString());
            var name = FittedTitle(title, 466);
            name.TextWrapping = TextWrapping.Wrap;
            name.MaxHeight = 44;
            var head=new DockPanel();
            var icon=new Grid{Width=54,Height=54};
            var backup=Sprite(kind=="modpack"?"chest":kind=="resourcepack"?"grass":"crystal",48);
            icon.Children.Add(backup);
            var image=new Image();
            icon.Children.Add(image);
            if(!cfg.Lite && project.TryGetProperty("icon_url",out var source) &&
               Uri.TryCreate(source.GetString(),UriKind.Absolute,out var url) && url.Scheme=="https" && url.IsDefaultPort && url.Host=="cdn.modrinth.com")
                LoadIcon(image,url,generation,backup);
            head.Children.Add(Gap(icon,0,0,14));
            var meta=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            meta.Children.Add(name);
            var by = Text(author + "   /   " + project.GetProperty("downloads").GetInt64().ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU")) + " скачиваний", 16, muted);
            meta.Children.Add(Gap(by,0,5));head.Children.Add(meta);info.Children.Add(Gap(head,0,0,0,16));
            string description = project.GetProperty("description").ToString();
            var paragraph = Text(description);
            paragraph.TextWrapping = TextWrapping.Wrap;
            var descScroll = new ScrollViewer { Content = paragraph, Height = 78, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            info.Children.Add(descScroll);
            string[] compatible = project.TryGetProperty("versions", out var vs) && vs.ValueKind == JsonValueKind.Array ?
                vs.EnumerateArray().Select(v => v.ToString()).ToArray() : [];
            info.Children.Add(Gap(Text(kind=="modpack"?"Версии Minecraft   /   Отдельная сборка":"Версии Minecraft", 16, muted), 0, 10, 0, 6));
            var versionRow = Line();
            if (compatible.Length == 0)
                versionRow.Children.Add(Text("Уточни на Modrinth"));
            var sorted = compatible.Reverse().OrderBy(v => v == target?.Version ? -1 : Regex.IsMatch(v, @"^\d+(\.\d+){1,2}$") ? 0 : 1).ToList();
            void Browse()
            {
                info.Children.Clear();
                var close = ActionButton("Назад", () => Detail(project, kind));
                close.Content = Line(Mark("back", ink, 1), Gap(Text("Назад"), 8));
                var search = Field("", "Поиск по версиям");
                search.Width = 334;
                search.Tag = "Номер версии";
                info.Children.Add(Line(close, Gap(search, 10)));
                var count = Gap(Text("", 16, muted), 0, 12, 0, 9);
                info.Children.Add(count);
                var list = List(info, 215);
                void Filter()
                {
                    list.Children.Clear();
                    var matches = sorted.Where(x => x.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                    count.Text = "Поддерживаемые версии: " + matches.Count;
                    foreach (var line in matches.Chunk(3))
                    {
                        var cells = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
                        foreach (var entry in line)
                        {
                            var cell = BoxTag(Text(entry));
                            cell.ToolTip = entry;
                            cells.Children.Add(Gap(cell, 0, 0, 6, 6));
                        }
                        list.Children.Add(cells);
                    }
                }
                Filter();
                search.TextChanged += (_, _) => Filter();
                search.Focus();
            }
            foreach (string item in sorted.Take(3))
            {
                var version = Text(item);
                version.MaxWidth = 95;
                version.ToolTip = item;
                versionRow.Children.Add(Gap(BoxTag(version), 0, 0, 6));
            }
            if (compatible.Length > 3)
            {
                var more = ButtonFor(Line(Text("+" + (compatible.Length - 3)), Gap(Mark("right", ink, 1), 7)), Browse, "Все поддерживаемые версии", surface);
                more.Padding = new Thickness(10, 4, 10, 5);
                more.ToolTip = "Все поддерживаемые версии";
                versionRow.Children.Add(more);
            }
            info.Children.Add(versionRow);
            var visit = ActionButton("Открыть на Modrinth", () => Open("https://modrinth.com/" + kind + "/" + slug));
            visit.Content = Line(Type("Modrinth", 16), Gap(Mark("link", ink, 1), 12));
            var buttons = Line();
            if (kind != "modpack")
            {
                var id = project.GetProperty("project_id").GetString()!;
                if(target!=null && installed.Contains(id))
                    buttons.Children.Add(Gap(ActionButton("В сборке",()=>Manage(target),true),0,0,10));
                if(kind=="mod" && !installed.Contains(id))
                {
                    bool planned=Planned(target,id);
                    var add=ActionButton(planned?"Добавлено":"Добавить",()=>PlanMod(target,id,title,compatible,()=>{RefreshQuick(id);Detail(project,kind);}),!planned);
                    add.IsEnabled=!planned;
                    buttons.Children.Add(Gap(add,0,0,10));
                }
                else buttons.Children.Add(Gap(ActionButton(installed.Contains(id)?"Другие":"Установить", () => ChooseTarget(id, title, kind, compatible,target), !installed.Contains(id)), 0, 0, 10));
            }
            var key = project.GetProperty("project_id").ToString();
            if (kind == "modpack") buttons.Children.Add(Gap(ActionButton("Выбрать выпуск", () => BrowsePacks(key, title), true), 0, 0, 12));
            var favorite = cfg.Stars.ContainsKey(key);
            var star = ButtonFor(Mark("star", favorite ? onAccent : ink), () =>
            {
                if (!cfg.Stars.Remove(key)) cfg.Stars[key] = project.Clone();
                Save();
                if (favorites) Find(); else Detail(project, kind);
            }, favorite ? "Убрать из избранного" : "В избранное", favorite ? accent : surface);
            star.ToolTip = favorite ? "Убрать из избранного" : "В избранное";
            star.Width = 48;
            var gallery=ActionButton("Фото",()=>ProjectGallery(key,title));
            gallery.Padding=new Thickness(10,8,10,8);
            buttons.Children.Add(Gap(gallery,0,0,8));
            if(!installed.Contains(key))buttons.Children.Add(visit);
            buttons.Children.Add(Gap(star, 12));
            info.Children.Add(Gap(buttons, 0, 18));
        }
        Border BoxTag(UIElement content) => new()
        {
            Background = surface,
            Child = content,
            Padding = new Thickness(9, 5, 9, 5)
        };
        Action? refreshDetail=null;
        refreshCatalog=()=>{
            if(generation!=request)return;
            ReadInstalled();foreach(var id in quickButtons.Keys)RefreshQuick(id);
            refreshDetail?.Invoke();
        };
        void RefreshQuick(string id)
        {
            if(!quickButtons.TryGetValue(id,out var b))return;
            bool exists=installed.Contains(id), planned=Planned(target,id);
            b.Content=Mark(exists?"check":planned?"clock":"plus",exists?Good:planned?brandColor:ink,2);
            b.ToolTip=exists?"Установлено":planned?"В очереди сборки":"Добавить в сборку";
            b.IsHitTestVisible=b.Focusable=!exists&&!planned;
            b.IsEnabled=!exists&&!planned;
            b.Opacity=1;
        }
        Action refreshFilter=()=>{};
        void Filters()
        {
            refreshFilter();
            categories.Children.Clear();
            foreach (var pair in new[] { ("Моды", "mod"), ("Шейдеры", "shader"), ("Ресурспаки", "resourcepack"), ("Готовые сборки", "modpack"), ("Датапаки", "datapack") })
            {
                categories.Children.Add(Gap(ActionButton(pair.Item1, () => { selected = pair.Item2; Filters(); Find(); }, pair.Item2 == selected), 0, 0, 8));
            }
            categories.Children.Add(Gap(ActionButton(favorites?"В каталог":"Избранное",()=>{int page=favorites?2:6;RecordRoute(new Route(page,state.Id,selected){MatchVersion=state.MatchVersion});Go(page);}),5));
        }

        const int pageSize=20;
        Button? selectedRow=null;
        var seen=new HashSet<string>();
        bool restoring=true;
        scroll.ScrollChanged+=(_,_)=>{if(!restoring&&state==route)state.Scroll=scroll.VerticalOffset;};
        void Find()
        {
            state.Kind=selected;state.Query=q.Text;state.Cached.Clear();state.Total=state.Offset=0;
            state.Scroll=0;state.SelectedProject="";restoring=false;
            scroll.ScrollToTop();
            LoadResults(false);
        }
        async void LoadResults(bool append)
        {
            int id=++seq;
            int offset=append?state.Offset:0;
            string kind=selected;
            if(!append)
            {
                seen.Clear();refreshDetail=null;quickButtons.Clear();selectedRow=null;info.Children.Clear();
                results.Children.Clear();
                inspector.Visibility=Visibility.Hidden;
            }
            pager.Children.Clear();
            pager.Children.Add(Text("Загрузка каталога…",16,muted));
            try
            {
                var facets = new List<string[]> { new[] { "project_type:" + kind } };
                if (kind == "mod") facets.Add(["client_side:required", "client_side:optional", "client_side:unknown"]);
                if (!favorites && kind!="modpack" && state.MatchVersion && target != null)
                {
                    if (GameEngine.IsHistorical(target.Version) && kind != "modpack")
                    {
                        results.Children.Clear();
                        pager.Children.Clear();results.Children.Add(Explain("Для " + target.Version + " дополнения из этого каталога не поддерживаются. Выбери другую сборку или переключи фильтр на все версии."));
                        return;
                    }
                    facets.Add(["versions:" + target.Version]);
                    if (kind == "mod" && target.Kind != "vanilla")
                        facets.Add(["categories:" + target.Kind]);
                    if (kind == "shader")
                        facets.Add(["categories:iris"]);
                }
                var encoded = Uri.EscapeDataString(JsonSerializer.Serialize(facets));
                JsonElement[] projects;
                if(favorites)
                {
                    projects=cfg.Stars.Values.Where(x=>x.GetProperty("project_type").ToString()==kind && x.GetProperty("title").ToString().Contains(state.Query.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
                    state.Total=projects.Length;
                }
                else if(!append && state.Cached.Count>0)
                {
                    projects=state.Cached.OrderBy(x=>x.Key).SelectMany(x=>x.Value).ToArray();
                }
                else
                {
                    using var doc=JsonDocument.Parse(await http.GetStringAsync($"https://api.modrinth.com/v2/search?limit={pageSize}&offset={offset}&facets="+encoded+"&query="+Uri.EscapeDataString(state.Query.Trim())));
                    if(seq!=id || request!=generation)return;
                    projects=doc.RootElement.GetProperty("hits").EnumerateArray().Select(p=>p.Clone()).ToArray();
                    state.Total=doc.RootElement.GetProperty("total_hits").GetInt32();
                    state.Cached[offset]=projects;
                }
                state.Offset=offset+projects.Length;
                if(projects.Length==0)state.Total=offset;
                var restoreId=state.SelectedProject;
                foreach (var project in projects)
                {
                    var x = project;
                    string key=x.GetProperty("project_id").ToString();
                    if(!seen.Add(key))continue;
                    Button? rowButton = null;
                    void Select()
                    {
                        if (selectedRow != null)
                            selectedRow.BorderThickness = new Thickness(0);
                        state.SelectedProject=key;
                        selectedRow = rowButton!;
                        selectedRow.BorderThickness = new Thickness(4, 0, 0, 0);
                        selectedRow.BorderBrush = Light ? C("148270") : accent;
                        inspector.Visibility = Visibility.Visible;
                        refreshDetail=()=>Detail(x,kind);
                        Detail(x, kind);
                        Transition(inspector,5);
                    }
                    rowButton = Item("crystal", x.GetProperty("title").ToString(), x.GetProperty("author").ToString(), kind!="mod" && installed.Contains(key)?"Есть":"", Select,
                        x.TryGetProperty("icon_url", out var url) ? url.GetString() : null);
                    rowButton.Height=72;
                    if(kind=="mod" && target!=null && target.Kind!="vanilla")
                    {
                        var pair=new DockPanel();
                        var quick=ButtonFor(Mark("plus",ink,1),()=>{
                            var versions=x.TryGetProperty("versions",out var values)&&values.ValueKind==JsonValueKind.Array?
                                values.EnumerateArray().Select(v=>v.ToString()).ToArray():Array.Empty<string>();
                            PlanMod(target,key,x.GetProperty("title").ToString(),versions,()=>{RefreshQuick(key);Select();});
                        },"Добавить "+x.GetProperty("title"),surface);
                        quick.Width=48;quick.Height=72;
                        quickButtons[key]=quick;RefreshQuick(key);
                        DockPanel.SetDock(quick,Dock.Right);
                        pair.Children.Add(Gap(quick,4,0,0,8));pair.Children.Add(rowButton);results.Children.Add(pair);
                    }
                    else results.Children.Add(rowButton);
                    if (selectedRow == null || (!append && key==restoreId))
                        Select();
                }
                pager.Children.Clear();
                if(!favorites && state.Offset<state.Total)
                    pager.Children.Add(Gap(ActionButton("Показать ещё",()=>LoadResults(true),true),0,0,16));
                pager.Children.Add(Text($"Показано {seen.Count} из {state.Total}",15,muted));
                if(restoring)
                {
                    scroll.ScrollToVerticalOffset(state.Scroll);
                    _ = Dispatcher.InvokeAsync(()=>restoring=false,System.Windows.Threading.DispatcherPriority.ContextIdle);
                }
                if (results.Children.Count == 0)
                    results.Children.Add(Explain(favorites ? "Пока пусто. Нажми звезду в карточке проекта в каталоге." : "Ничего не найдено."));
            }
            catch(Exception)
            {
                if(id!=seq || generation!=request)return;
                pager.Children.Clear();
                pager.Children.Add(Text("Не удалось загрузить.",15,muted));
                pager.Children.Add(Gap(ActionButton("Повторить",()=>LoadResults(append)),10));
            }
        }
        row.Children.Add(ActionButton("Найти", Find, true));
        var choose=ActionButton(target==null?"Выбрать сборку":target.Name,()=>PickCatalogPack(selected));
        choose.MaxWidth=282;
        choose.ToolTip=target==null?"Выбрать сборку":target.Name+"  /  Сменить сборку";
        row.Children.Add(Gap(choose,12));
        refreshFilter=()=>choose.Visibility=selected=="modpack"?Visibility.Collapsed:Visibility.Visible;
        refreshFilter();
        if (target != null && !favorites)
        {
            Button filter = null!;
            void Update()
            {
                var label = Text(state.MatchVersion ? "Версия " + target.Version + " · " + Loader(target) : "Все версии", 16, state.MatchVersion ? onAccent : ink);
                label.MaxWidth = 226;
                filter.Content = label;
                filter.Background = state.MatchVersion ? accent : surface;
            }
            filter = ActionButton("Фильтр по сборке", () => { state.MatchVersion = !state.MatchVersion; cfg.MatchVersion=state.MatchVersion; Save(); Update(); Find(); });
            filter.ToolTip = "Фильтр версии для сборки «" + target.Name + "»";
            row.Children.Add(Gap(filter, 10));
            void SetFilter()=>filter.Visibility=selected=="modpack"?Visibility.Collapsed:Visibility.Visible;
            refreshFilter+=SetFilter;SetFilter();
            Update();
        }
        if(target!=null)row.Children.Add(Gap(ActionButton("К сборке",()=>Manage(target)),10));
        q.KeyDown += (_, e) => { if (e.Key == Key.Enter) Find(); };
        Filters();
        LoadResults(false);
    }
}



