using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Text.RegularExpressions;
using Path = System.IO.Path;

namespace LauncherLab;

public partial class MainWindow
{
    void ChooseTarget(string project, string title, string kind, string[] versionsForProject, Pack? bound=null)
    {
        if(bound!=null)
        {
            if(bound.Standalone || !cfg.Packs.Contains(bound) || GameEngine.IsHistorical(bound.Version) ||
               (kind=="mod" && bound.Kind=="vanilla") || (kind=="shader" && bound.Kind is not ("fabric" or "neoforge")))
            {
                Notice("Нужна другая сборка",kind=="shader"?"Для установки с Iris выбери сборку на Fabric или NeoForge.":"Выбери сборку с подходящим загрузчиком.");return;
            }
            if(kind!="shader" && versionsForProject.Length>0 && !versionsForProject.Contains(bound.Version))
            {Notice("Другая версия Minecraft","Для "+bound.Version+" нет совместимого выпуска.");return;}
            if(kind=="mod"){BoundMod(bound,project,title,versionsForProject);return;}
            if(kind=="datapack"){ChooseWorld(bound,project,title);return;}
            var confirm=Dialog("Добавить в сборку?");
            confirm.Children.Add(Type(bound.Name+"   /   "+bound.Version,22));
            confirm.Children.Add(Gap(Explain(title+(kind=="shader"?" • Установим Iris и зависимости, активируем шейдер.":" • Включи ресурспак в настройках игры.")),0,14,0,18));
            confirm.Children.Add(Line(ActionButton("Установить",()=>InstallAddon(bound,project,title,kind,bound.Folder),true),Gap(ActionButton("Отмена",Dismiss),10)));
            return;
        }
        if (kind == "mod") { ChooseMod(project, title, versionsForProject); return; }
        var page = Dialog("Куда установить?", 772);
        var label = Type(title, 24);
        label.ToolTip = title;
        page.Children.Add(label);
        bool requireLoader = kind == "shader" || kind == "mod";
        string info = kind switch
        {
            "shader" => "Установлю шейдер, Iris и необходимые зависимости. Шейдер станет активным в этой сборке.",
            "mod" => "Установлю мод для выбранного загрузчика и его обязательные зависимости. Моды выполняют код при запуске игры.",
            "datapack" => "Датапак будет добавлен в выбранный мир этой сборки.",
            _ => "Ресурспак появится в списке пакетов ресурсов игры."
        };
        page.Children.Add(Gap(Explain(info), 0, 8, 0, 14));
        var targets = cfg.Packs.Where(p => !p.Standalone && !GameEngine.IsHistorical(p.Version) &&
            (!requireLoader || (kind == "mod" ? p.Kind != "vanilla" : p.Kind is "fabric" or "neoforge"))).OrderByDescending(p => p.Id == cfg.Active).ToList();
        bool Match(Pack p) => kind == "shader" || versionsForProject.Length == 0 || versionsForProject.Contains(p.Version);
        if (targets.Count == 0)
        {
            page.Children.Add(Gap(Explain(requireLoader ? "Сначала создай сборку с подходящим загрузчиком в разделе «Мои сборки»." : "Сначала создай сборку в разделе «Мои сборки».", ink), 0, 6, 0, 14));
        }
        else
        {
            var list = List(page, Math.Min(216, targets.Count * 72));
            foreach (var p in targets)
            {
                bool match = Match(p);
                var b = Item("chest", p.Name, p.Version + "  /  " + Loader(p), match ? (kind == "datapack" ? "Выбрать мир" : "Установить") : "Другая версия", () =>
                {
                    if (kind == "datapack")
                    {
                        ChooseWorld(p, project, title);
                        return;
                    }
                    InstallAddon(p, project, title, kind, p.Folder);
                });
                b.Height = 64;
                b.IsEnabled = match;
                list.Children.Add(b);
            }
        }
        page.Children.Add(Gap(Line(ActionButton("Создать сборку", () => StartPack(), targets.Count == 0), Gap(ActionButton("Отмена", Dismiss), 12)), 0, 15));
    }
    async void BoundMod(Pack p,string project,string title,string[] known)
    {
        var box=Dialog("Ищем совместимые файлы");
        var modal=popup;
        box.Children.Add(Explain(p.Name+"  /  "+Loader(p)+" "+p.Version));
        box.Children.Add(Gap(ActionButton("Отмена",Dismiss),0,15));
        using var cts=new CancellationTokenSource();
        void Cancel(object sender,RoutedEventArgs e)=>cts.Cancel();
        box.Unloaded+=Cancel;
        try
        {
            var files=await ModInstaller.Choices(project,p.Version,p.Kind,cts.Token);
            if(popup!=modal)return;
            if(files.Length==0)Notice("Нет подходящих файлов",title+"  /  "+Loader(p)+" "+p.Version);
            else ModFiles(p,project,title,known,files);
        }
        catch(Exception ex){if(modal==popup)Notice("Не удалось получить файлы",SafeMessage(ex));}
        finally{box.Unloaded-=Cancel;}
    }
    void ChooseWorld(Pack p, string project, string title)
    {
        try
        {
            ValidateFolder(p);
            string root = Path.Combine(p.Folder, "saves");
            var worlds = Directory.Exists(root) && !File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint) ?
                Directory.GetDirectories(root).Where(d => !File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint) && File.Exists(Path.Combine(d, "level.dat"))).ToArray() : [];
            if (worlds.Length == 0)
            {
                Notice("Миры не найдены", "Создай мир в выбранной сборке и закрой игру перед установкой датапака.");
                return;
            }
            var d = Dialog("Выбери мир");
            var list = List(d, 252);
            foreach (string world in worlds)
                list.Children.Add(Item("grass", Path.GetFileName(world), p.Name, "Установить", () => InstallAddon(p, project, title, "datapack", world)));
            d.Children.Add(ActionButton("Отмена", Dismiss));
        }
        catch (Exception e) { Notice("Не удалось открыть список миров", SafeMessage(e)); }
    }

    sealed class TransferProgress(IProgress<(string Text, double Percent)> status) : IProgress<string>
    {
        public void Report(string message)
        {
            var parts = Regex.Match(message, @"^(\d+)/(\d+)\D+(\d+)%");
            double percent = -1;
            if (parts.Success)
            {
                int file = int.Parse(parts.Groups[1].Value), total = int.Parse(parts.Groups[2].Value), current = int.Parse(parts.Groups[3].Value);
                if (total > 0)
                    percent = (100d * (file - 1) + current) / total;
            }
            status.Report((message, percent));
        }
    }

    void UpdateMods(Pack p)
    {
        if (!cfg.Projects.TryGetValue(p.Id, out var ids) || ids.Count == 0)
        {
            Notice("Обновление модов", "Сначала установи моды из каталога или импортируй сборку."); return;
        }
        var body = Dialog("Обновить моды сборки?");
        body.Children.Add(Explain("Сначала сохраним ZIP миров. Установим стабильные обновления для распознанных модов " + Loader(p) + " " + p.Version + ". Старые файлы останутся в папке сборки .8to1-history. Если загрузка или проверка завершится ошибкой, замена отменится."));
        body.Children.Add(Gap(Line(ActionButton("Обновить моды", () => Work("Моды  /  " + p.Name, async (progress, ct) =>
        {
            ValidateFolder(p);
            await Task.Run(()=>BackupBeforeChange(p,progress,ct),ct);
            var tracked = new List<string>();
            var result = await ModInstaller.Apply(p, ids.ToArray(), new TransferProgress(progress), tracked, ct);
            cfg.Projects[p.Id] = ids.Concat(tracked).Distinct().ToList();
            Save();
            return result;
        }), true), Gap(ActionButton("Отмена", Dismiss), 8)), 0, 18));
    }
    void InstallAddon(Pack p, string project, string title, string kind, string folder, string? releaseId = null)
    {
        Work(p.Name + "  /  " + title, async (progress, ct) =>
        {
            ValidateFolder(p);
            var tracked = new List<string>();
            string filename = await ModInstaller.InstallAsync(project, kind, p.Version, p.Kind, folder, new TransferProgress(progress), ct, tracked, releaseId);
            if (tracked.Count > 0)
            {
                cfg.Projects[p.Id] = cfg.Projects.GetValueOrDefault(p.Id, []).Concat(tracked).Distinct().ToList();
                Save();
            }
            string result = filename + "\n\nСборка: " + p.Name + " / " + p.Version;
            if (kind == "mod") result += " / " + Loader(p) + "\nМодов с обязательными зависимостями: " + tracked.Count;
            if (kind == "shader")
            {
                try
                {
                    ShaderConfig.Select(p.Folder, filename);
                    result += "\nШейдер включён в Iris. Сменить его можно в разделе «Мои сборки».";
                }
                catch (Exception e) { result += "\nФайлы загружены, но включить шейдер не удалось. " + SafeMessage(e); }
            }
            return result;
        },ticket:kind=="datapack"?null:new DownloadRecord(p.Id,kind,title,project,releaseId));
    }
}

