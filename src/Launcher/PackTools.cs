using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace LauncherLab;

public partial class MainWindow
{
    Image CoverImage(string key, int width)
    {
        var pic = new Image
        {
            Source = Landscape.Get(key == "Ночь", key == "День", key == "Ночь" ? "Зима" : key == "День" ? "Лето" : "Осень"),
            Width = width,
            Height = width / 2,
            Stretch = System.Windows.Media.Stretch.UniformToFill
        };
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(pic, System.Windows.Media.BitmapScalingMode.NearestNeighbor);
        return pic;
    }
    string PackIcon(Pack p) => cfg.Icons.GetValueOrDefault(p.Id, p.Kind=="vanilla"?"grass":p.Kind=="fabric"?"crystal":"chest");
    void ArchiveMod(Pack p, string file)
    {
        ValidateFolder(p);
        if (Busy || running) throw new IOException("Сборка занята.");
        var mods = Path.Combine(p.Folder, "mods");
        PackArchive.PlainDirectory(mods);
        if (Path.GetDirectoryName(Path.GetFullPath(file)) != mods ||
            !(file.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase)) ||
            File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Недопустимый файл.");
        var backup = Path.Combine(p.Folder, ".8to1-removed", Guid.NewGuid().ToString("N"));
        PackArchive.PlainDirectory(backup);
        Directory.CreateDirectory(backup);
        File.Move(file, Path.Combine(backup, Path.GetFileName(file)));
    }

    static string? IdentifyMod(string path, Pack p)
    {
        var id = ModInstaller.ReadMod(path, p);
        if (p.Kind is "forge" or "neoforge" && Path.GetFileName(path).StartsWith("OptiFine_", StringComparison.OrdinalIgnoreCase))
        {
            using var zip = ZipFile.OpenRead(path);
            if (!Path.GetFileName(path).StartsWith("OptiFine_" + p.Version + "_", StringComparison.OrdinalIgnoreCase) ||
                !zip.Entries.Any(e => e.FullName.EndsWith("optifine/OptiFineTransformationService.class", StringComparison.OrdinalIgnoreCase)))
                return null;
            return "optifine";
        }
        return id;
    }

    static string AuditMods(Pack p)
    {
        ValidateFolder(p);
        var dir = Path.Combine(p.Folder, "mods");
        PackArchive.PlainDirectory(dir);
        if (!Directory.Exists(dir)) return "Активных модов нет.";
        var ids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var issues = new List<string>();
        foreach (var path in Directory.EnumerateFiles(dir, "*.jar"))
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Ссылка в папке модов.");
            var id = IdentifyMod(path, p);
            if (id == null) issues.Add("Не удалось распознать для " + Loader(p) + " — " + Path.GetFileName(path));
            else if (!ids.TryAdd(id, Path.GetFileName(path))) issues.Add("Дубликат " + id + " — " + ids[id] + " и " + Path.GetFileName(path));
        }
        if (ids.ContainsKey("optifine"))
            foreach (var id in new[] { "sodium", "embeddium", "rubidium", "iris", "oculus" })
                if (ids.ContainsKey(id)) issues.Add("Конфликт OptiFine и " + id);
        return "Распознано модов: " + ids.Count + "\n" + (issues.Count == 0 ? "Дубликатов и известных конфликтов рендера нет." : string.Join("\n", issues)) +
            "\n\nПроверка по метаданным JAR не выявляет все конфликты во время игры.";
    }

    async Task<Pack> CopyProfile(Pack p, CancellationToken ct)
    {
        ValidateFolder(p);
        string id = Guid.NewGuid().ToString("N");
        string dest = Instance(Library(p), id);
        string tmp = dest + ".partial";
        PackArchive.PlainDirectory(tmp);
        if (Directory.Exists(tmp)) throw new IOException("Папка уже существует.");
        Directory.CreateDirectory(tmp);
        try
        {
            async Task Copy(string folder, int depth)
            {
                if (depth > 32) throw new IOException("Слишком много вложенных папок.");
                foreach (var path in Directory.EnumerateFileSystemEntries(folder))
                {
                    ct.ThrowIfCancellationRequested();
                    var attr = File.GetAttributes(path);
                    var name = Path.GetFileName(path);
                    bool directory = attr.HasFlag(FileAttributes.Directory);
                    if (depth == 0 && !(directory ? name is "mods" or "config" or "defaultconfigs" or "resourcepacks" or "shaderpacks" or "texturepacks"
                        : name is "options.txt" or ".8to1-content.json")) continue;
                    if (attr.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Не копирую ссылки.");
                    var target = Path.Combine(tmp, Path.GetRelativePath(p.Folder, path));
                    if (directory) { Directory.CreateDirectory(target); await Copy(path, depth + 1); }
                    else
                    {
                        using var input = File.OpenRead(path);
                        using var output = new FileStream(target, FileMode.CreateNew);
                        await input.CopyToAsync(output, ct);
                    }
                }
            }
            var next = p with { Id = id, Folder = dest, ArchiveDigest=null, Name = p.Name[..Math.Min(40, p.Name.Length)] + " (копия)", LoaderVersion = GameEngine.Pinned(p) };
            if (Directory.Exists(p.Folder)) await Copy(p.Folder, 0);
            ct.ThrowIfCancellationRequested();
            Directory.Move(tmp, dest);
            return next;
        }
        finally { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }
    }

    void PackTools(Pack p)
    {
        if (Busy || running) { Notice("Сборка занята", "Заверши загрузки и закрой игру."); return; }
        var body = Dialog("Дополнительно", 780);
        body.Children.Add(Type(p.Name, 24));
        body.Children.Add(Gap(Explain("Значок сборки"), 0, 12, 0, 8));
        var icons = Line();
        foreach (var (key, title) in new[] { ("chest", "Сундук"), ("grass", "Трава"), ("crystal", "Кристалл") })
            icons.Children.Add(Gap(ButtonFor(Line(Sprite(key, 34), Gap(Text(title), 9)), () =>
            {
                cfg.Icons[p.Id] = key; Save(); Manage(p);
            }, title, PackIcon(p) == key ? surface : panel), 0, 0, 10));
        body.Children.Add(icons);
        body.Children.Add(Gap(Explain("Обложка в списке сборок"), 0, 12, 0, 8));
        var covers = Line();
        foreach (var key in new[] { "День", "Закат", "Ночь", "Без обложки" })
        {
            var b = ButtonFor(key == "Без обложки" ? (System.Windows.FrameworkElement)Text(key) : CoverImage(key, 100), () =>
            {
                if (key == "Без обложки") cfg.Covers.Remove(p.Id); else cfg.Covers[p.Id] = key;
                Save(); Go(3);
            }, key, surface);
            b.Height = 58; b.ToolTip = key;
            covers.Children.Add(Gap(b, 0, 0, 8));
        }
        body.Children.Add(covers);
        body.Children.Add(Gap(Explain("Копия включает моды, ресурсы и настройки. Миры и журналы остаются в оригинале."), 0, 20, 0, 10));
        body.Children.Add(Line(ActionButton("Дублировать", () => Work("Копия / " + p.Name, async (progress, ct) =>
        {
            var clone = await Task.Run(() => CopyProfile(p, ct), ct);
            cfg.Packs.Add(clone); cfg.Icons[clone.Id] = PackIcon(p);
            if (cfg.Covers.TryGetValue(p.Id, out var cover)) cfg.Covers[clone.Id] = cover;
            cfg.Projects[clone.Id] = cfg.Projects.GetValueOrDefault(p.Id, []).ToList();
            SelectPack(clone);
            return "Создана сборка " + clone.Name + ". Проверь файлы игры перед запуском.";
        }), true), Gap(ActionButton("Закрыть", Dismiss), 10)));
        if (p.Kind == "vanilla") return;
        body.Children.Add(Gap(Line(ActionButton("Проверить моды", () => Work("Проверка модов", (_, ct) => Task.Run(() => AuditMods(p), ct))),
            Gap(ActionButton("Из избранного", () => BatchPicker(p)), 10)), 0, 20));
        if (p.Kind is "forge" or "neoforge")
        {
            body.Children.Add(Gap(Explain("Для OptiFine сверь версию загрузчика на сайте автора. Выбирай только официальный файл JAR для " + p.Version + "."), 0, 16, 0, 8));
            body.Children.Add(Line(ActionButton("Сайт OptiFine", () => Open("https://optifine.net/downloads")),
                Gap(ActionButton("Добавить OptiFine", () => ImportOptiFine(p)), 10)));
        }
    }

    void ImportOptiFine(Pack p)
    {
        var picker = new OpenFileDialog { Filter = "OptiFine|OptiFine_*.jar" };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            ValidateFolder(p);
            var dir = Path.Combine(p.Folder, "mods");
            PackArchive.PlainDirectory(dir);
            if (IdentifyMod(picker.FileName, p) != "optifine") throw new InvalidDataException("Проверь версию и формат OptiFine.");
            Directory.CreateDirectory(dir);
            if (Directory.EnumerateFiles(dir, "OptiFine_*.jar").Any()) throw new IOException("В сборке уже есть OptiFine.");
            File.Copy(picker.FileName, Path.Combine(dir, Path.GetFileName(picker.FileName)), false);
            Manage(p);
        }
        catch (Exception e) { Notice("Не удалось добавить OptiFine", SafeMessage(e)); }
    }

    void BatchPicker(Pack p)
    {
        var d = Dialog("Моды из избранного", 790);
        d.Children.Add(Explain(Loader(p) + " / " + p.Version + ". Сначала проверим все моды и обязательные зависимости. Моды выполняют код при запуске игры."));
        var list = List(d, 232);
        var selected = new HashSet<string>();
        foreach (var pair in cfg.Stars.Where(x => x.Value.GetProperty("project_type").ToString() == "mod"))
        {
            var title = pair.Value.GetProperty("title").ToString();
            var b = ActionButton(title, () => { });
            b.Click += (_, _) => { if (!selected.Add(pair.Key)) selected.Remove(pair.Key); b.Content = Text((selected.Contains(pair.Key) ? "[+]  " : "") + title); };
            list.Children.Add(Gap(b, 0, 6));
        }
        if (list.Children.Count == 0) list.Children.Add(Explain("Отметь моды звёздочкой в каталоге."));
        d.Children.Add(Gap(Line(ActionButton("Установить", () =>
        {
            if (selected.Count == 0) { Notice("Ничего не выбрано", "Выбери хотя бы один мод."); return; }
            var ids = selected.ToArray();
            Work("Моды / " + p.Name, async (progress, ct) =>
            {
                ValidateFolder(p);
                var added = await ModInstaller.Batch(p, ids, new TransferProgress(progress), ct);
                cfg.Projects[p.Id] = cfg.Projects.GetValueOrDefault(p.Id, []).Concat(added).Distinct().ToList();
                Save(); return "Проверено и установлено с зависимостями: " + added.Length;
            });
        }, true), Gap(ActionButton("Назад", () => PackTools(p)), 10)), 0, 14));
    }
}
