using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    void ChooseMod(string project, string title, string[] knownVersions)
    {
        var page = Dialog("Куда установить мод?", 820);
        var modal = popup;
        page.Children.Add(Type(title, 24));
        page.Children.Add(Gap(Explain("Выбери сборку. Проверяем версию Minecraft и загрузчик по файлам Modrinth."), 0, 8, 0, 14));
        var targets = cfg.Packs.Where(p => !p.Standalone && p.Kind != "vanilla" && !GameEngine.IsHistorical(p.Version))
            .OrderByDescending(p => p.Id == cfg.Active).ToList();
        if (targets.Count == 0)
            page.Children.Add(Explain("Для модов создай сборку с Forge, NeoForge или Fabric.", ink));
        else
        {
            var list = List(page, Math.Min(232, targets.Count * 76));
            var token = new CancellationTokenSource();
            page.Unloaded += (_, _) => { token.Cancel(); token.Dispose(); };
            var queries = new Dictionary<(string, string), Task<ModInstaller.ModChoice[]>>();
            var slots = new SemaphoreSlim(3);
            async Task<ModInstaller.ModChoice[]> Fetch(Pack p, CancellationToken ct)
            {
                await slots.WaitAsync(ct);
                try { return await ModInstaller.Choices(project, p.Version, p.Kind, ct); }
                finally { slots.Release(); }
            }
            foreach (var p in targets)
            {
                var cell = new Border();
                list.Children.Add(cell);
                void Row(string action, Action? click, string? tip = null)
                {
                    var b = Item("chest", p.Name, p.Version + "  /  " + Loader(p), action, () => click?.Invoke());
                    b.Height = 68;
                    b.IsEnabled = click != null;
                    if (tip != null) b.ToolTip = tip;
                    cell.Child = b;
                }
                async Task Check()
                {
                    Row("Проверка…", null);
                    var key = (p.Version, p.Kind);
                    try
                    {
                        if (!queries.TryGetValue(key, out var task))
                            queries[key] = task = Fetch(p, token.Token);
                        var choices = await task;
                        if (modal != popup) return;
                        if (choices.Length == 0) Row("Нет файла для " + Loader(p)+" "+p.Version, null);
                        else Row("Выбрать файл", () => ModFiles(p, project, title, knownVersions, choices), choices[0].Filename);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                    catch (Exception ex)
                    {
                        queries.Remove(key);
                        if (modal == popup) Row("Повторить", () => _ = Check(), SafeMessage(ex));
                    }
                }
                if (knownVersions.Length > 0 && !knownVersions.Contains(p.Version)) Row("Не для Minecraft "+p.Version, null);
                else _ = Check();
            }
        }
        page.Children.Add(Gap(Line(ActionButton("Создать сборку", () => StartPack(), targets.Count == 0), Gap(ActionButton("Отмена", Dismiss), 12)), 0, 16));
    }

    void ModFiles(Pack p, string project, string title, string[] knownVersions, ModInstaller.ModChoice[] choices)
    {
        var page = Dialog("Выбор файла", 850);
        page.Children.Add(Type(p.Name+"  /  "+title + "  /  " + Loader(p) + "  " + p.Version, 24));
        page.Children.Add(Gap(Explain("Нажми «Установить» у нужного файла. Обязательные зависимости загрузятся вместе с ним. Моды выполняют код при запуске игры."), 0, 8, 0, 12));
        var list = List(page, Math.Min(242, choices.Length * 80));
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            ValidateFolder(p);
            var mods = Path.Combine(p.Folder, "mods");
            if (Directory.Exists(mods))
            {
                PackArchive.PlainDirectory(mods);
                foreach (var path in Directory.EnumerateFiles(mods))
                {
                    if (path.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
                        disabled.Add(Path.GetFileName(path)[..^9]);
                    else if (path.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                        active.Add(Path.GetFileName(path));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Notice("Папка модов недоступна", SafeMessage(ex)); return;
        }
        int offset = 0;
        void More()
        {
            if (offset > 0) list.Children.RemoveAt(list.Children.Count - 1);
            foreach (var choice in choices.Skip(offset).Take(20))
            {
                var channel = choice.Channel switch { "release" => "Релиз", "beta" => "Бета", _ => "Альфа" };
                var details = $"{channel}   /   {choice.Size / 1048576d:0.00} МБ   /   Зависимостей: {choice.Required}";
                var state = active.Contains(choice.Filename) ? "Проверить" : disabled.Contains(choice.Filename) ? "Выключен" : "Установить";
                var b = Item("chest", choice.Filename, details, state,
                    () => {
                        if(choice.Required>0)DependencySummary(p,project,title,knownVersions,choices,choice);
                        else InstallAddon(p,project,title,"mod",p.Folder,choice.Id);
                    });
                b.IsEnabled = state != "Выключен";
                b.ToolTip = choice.Filename;
                list.Children.Add(b);
            }
            offset += 20;
            if (offset < choices.Length) list.Children.Add(ActionButton("Ещё версии", More));
        }
        More();
        var buttons=Line();
        if(route.Id=="")buttons.Children.Add(Gap(ActionButton("К выбору сборки",()=>ChooseMod(project,title,knownVersions)),0,0,10));
        buttons.Children.Add(ActionButton("К сборке",()=>Manage(p)));
        buttons.Children.Add(Gap(ActionButton("Отмена",Dismiss),10));
        page.Children.Add(Gap(buttons,0,16));
    }
}
