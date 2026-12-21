using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    void ImportFile()
    {
        var picker = new OpenFileDialog { Title = "Импорт сборки", Filter = "Modrinth (*.mrpack)|*.mrpack", CheckFileExists = true };
        if (picker.ShowDialog(this) == true) ConfirmImport(picker.FileName, null);
    }
    async void BrowsePacks(string project, string title)
    {
        var dialog = Dialog("Версия сборки  /  " + title, 790);
        var results = List(dialog, 320);
        results.Children.Add(Text("Получаем список версий…", 16, muted));
        dialog.Children.Add(Gap(ActionButton("Назад", Dismiss), 0, 16));
        try
        {
            int count = 0;
            using var json = JsonDocument.Parse(await http.GetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(project) + "/version"));
            results.Children.Clear();
            foreach (var entry in json.RootElement.EnumerateArray())
            {
                var file = entry.GetProperty("files").EnumerateArray().FirstOrDefault(f => f.GetProperty("filename").ToString().EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase));
                if (file.ValueKind != JsonValueKind.Object) continue;
                var data = new ContentFile(file.GetProperty("filename").ToString(), new() { { "sha512", file.GetProperty("hashes").GetProperty("sha512").ToString() } }, [file.GetProperty("url").ToString()], file.GetProperty("size").GetInt64());
                if (data.Project != project) continue;
                var line = string.Join(", ", entry.GetProperty("game_versions").EnumerateArray().Select(v => v.ToString())) + "  /  " + string.Join(", ", entry.GetProperty("loaders").EnumerateArray().Select(v => v.ToString()));
                var release = entry.GetProperty("name").ToString();
                var notes = entry.TryGetProperty("changelog", out var changes) ? changes.ToString() : "";
                var size = $"{data.fileSize / 1048576d:0.00} МБ";
                var added=cfg.Packs.FirstOrDefault(x=>x.ArchiveDigest==data.Digest && Directory.Exists(x.Folder));
                if(added!=null){results.Children.Add(Item("chest",release,line+"  /  Уже добавлена","Открыть",()=>Manage(added)));count++;continue;}
                results.Children.Add(Item("chest", release, line + "  /  " + size, "Подробнее", () =>
                {
                    var details = Dialog("О сборке", 800);
                    details.Children.Add(Type(release, 24));
                    details.Children.Add(Gap(Explain(line + "  /  Архив " + size), 0, 10, 0, 12));
                    details.Children.Add(new ScrollViewer { Content = Explain(string.IsNullOrWhiteSpace(notes) ? "Автор не указал изменения." : notes[..Math.Min(notes.Length, 6000)]), MaxHeight = 255, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
                    details.Children.Add(Gap(Line(ActionButton("Импорт", () => ConfirmImport(data.path, data), true), Gap(ActionButton("Назад", () => BrowsePacks(project, title)), 10)), 0, 15));
                }));
                if (++count >= 80) break;
            }
            if (count == 0) results.Children.Add(Explain("Здесь нет поддерживаемых архивов .mrpack."));
        }
        catch (Exception e) { results.Children.Clear(); results.Children.Add(Explain(SafeMessage(e))); }
    }
    async void ConfirmImport(string file, ContentFile? download)
    {
        if(Busy){Notice("Идёт загрузка","Дождись завершения загрузок перед импортом.");return;}
        // A catalog entry already has a verified digest. Local archives need a streaming comparison.
        string digest;
        var page=generation;
        var owner=popup;
        try
        {
            if(download!=null)digest=download.Digest;
            else
            {
                await using var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,65536,true);
                digest=Convert.ToHexStringLower(await System.Security.Cryptography.SHA512.HashDataAsync(input));
            }
        }
        catch(Exception ex){Notice("Ошибка чтения сборки",SafeMessage(ex));return;}
        if(generation!=page||owner!=popup||Busy)return;
        var previous=cfg.Packs.FirstOrDefault(p=>digest.Length==128 && p.ArchiveDigest==digest && Directory.Exists(p.Folder));
        if(previous!=null)
        {
            var existing=Dialog("Сборка уже добавлена");
            existing.Children.Add(Explain(previous.Name+"  /  "+Loader(previous)+"  "+previous.Version+"\nЭтот архив уже есть в библиотеке. Повторно скачивать его не нужно."));
            existing.Children.Add(Gap(Line(ActionButton("Открыть сборку",()=>Manage(previous),true),
                Gap(ActionButton("Закрыть",Dismiss),8)),0,15));
            return;
        }
        var dialog = Dialog("Импортировать сборку?", 720);
        dialog.Children.Add(Explain(Path.GetFileName(file) + "\n\n8to1 создаст отдельный профиль. Предыдущая сборка и её миры останутся без изменений. Будут загружены обязательные файлы клиента из Modrinth. Моды выполняют код при запуске игры. Выбирай только знакомые источники. Игру можно скачать после импорта."));
        string root = cfg.Folder;
        dialog.Children.Add(Gap(Line(ActionButton("Импортировать", () => Work("Импорт  /  " + Path.GetFileName(file), async (progress, ct) =>
        {
            var saved=cfg.Packs.FirstOrDefault(x=>digest.Length==128 && x.ArchiveDigest==digest && Directory.Exists(x.Folder));
            if(saved!=null)return "Сборка «"+saved.Name+"» уже есть в библиотеке.";
            if (Official(root)) throw new IOException("Недопустимая папка для импорта.");
            string? temp = null;
            try
            {
                if (download != null)
                {
                    temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mrpack");
                    await ContentFiles.FetchResumable(download,temp,Path.Combine(root,".8to1-downloads"), x => progress.Report(("Загрузка архива", x)), ct);
                }
                using var guard=download==null?new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,65536,true):null;
                if(guard!=null && Convert.ToHexStringLower(await System.Security.Cryptography.SHA512.HashDataAsync(guard,ct))!=digest)
                    throw new IOException("Архив изменился. Выбери файл заново.");
                var result = await Task.Run(() => PackArchive.Import(temp ?? file, root, progress, ct), ct);
                var original=result.Pack.Name;
                string unique=original;
                for(int n=2;cfg.Packs.Any(x=>x.Name.Equals(unique,StringComparison.OrdinalIgnoreCase));n++)
                    unique=original[..Math.Min(original.Length,40)]+" ("+n+")";
                result=result with { Pack=result.Pack with { ArchiveDigest=digest,ModrinthProject=download?.Project,Name=unique } };
                cfg.Packs.Add(result.Pack);
                cfg.Projects[result.Pack.Id] = result.Projects;
                SelectPack(result.Pack);
                return $"{result.Pack.Name}  /  {Loader(result.Pack)} {result.Pack.Version}\nУстановлено файлов: {result.Count}. Открой «Мои сборки» для установки игры.";
            }
            finally { if (temp != null) File.Delete(temp); }
        }, ticket: new DownloadRecord("", "pack", file, download == null ? "" : JsonSerializer.Serialize(download))), true), Gap(ActionButton("Отмена", Dismiss), 10)), 0, 20));
    }
    void ExportFile(Pack p)
    {
        var dialog = Dialog("Экспорт .mrpack");
        dialog.Children.Add(Explain("В архив войдут версия игры, загрузчик и ссылки на активные моды, шейдеры и ресурспаки из каталога. Миры, конфигурация и аккаунты останутся на компьютере. Для файлов без ссылки экспорт остановится."));
        dialog.Children.Add(Gap(Line(ActionButton("Выбрать файл", () =>
        {
            var picker = new SaveFileDialog
            {
                Title = "Создать новый файл",
                Filter = "Modrinth (*.mrpack)|*.mrpack",
                DefaultExt = ".mrpack",
                FileName = Regex.Replace(p.Name, @"[^\p{L}\d._ -]", "_") + ".mrpack"
            };
            if (picker.ShowDialog(this) != true) return;
            var target = picker.FileName;
            if (File.Exists(target)) { Notice("Файл уже есть", "Выбери другое имя для экспорта."); return; }
            Work("Экспорт  /  " + p.Name, (_, ct) => { ValidateFolder(p); return Task.Run(() => PackArchive.Export(p, target, ct), ct); });
        }, true), Gap(ActionButton("Отмена", Dismiss), 8)), 0, 18));
    }
}
