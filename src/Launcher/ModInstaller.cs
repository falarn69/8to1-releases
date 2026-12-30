using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

// Reads public Modrinth metadata, resolves the dependency graph and installs
// verified files. No local paths, file hashes or account details are uploaded.
internal static class ModInstaller
{
    const string Iris = "YL57xq9U", Sodium = "AANobbMI";
    const long MaxFile = 512L * 1024 * 1024;
    static readonly SemaphoreSlim Gate = new(1, 1);
    static readonly HttpClient Http = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
    })
    {
        Timeout = TimeSpan.FromSeconds(45),
        DefaultRequestHeaders = { { "User-Agent", "8to1-Launcher/0.16.0 (Modrinth installer)" } }
    };

    // folder is an instance root except for datapacks, where it must be a
    // selected world directory containing level.dat. Returns a basename only.
    public static async Task<string> InstallAsync(string projectId, string kind, string version,
        string loader, string folder, IProgress<string> progress, CancellationToken ct, List<string>? installedMods = null, string? selectedVersion = null)
    {
        kind = kind.Trim().ToLowerInvariant();
        loader = loader.Trim().ToLowerInvariant();
        if (kind is not ("mod" or "shader" or "resourcepack" or "datapack"))
            throw new InvalidDataException("Неизвестный тип дополнения.");
        if ((kind == "mod" && loader is not ("fabric" or "forge" or "neoforge")) || (kind == "shader" && loader is not ("fabric" or "neoforge")))
            throw new InvalidDataException("Выбери профиль с совместимым загрузчиком. Для Iris нужен Fabric или NeoForge.");
        if (kind is "mod" or "shader" && !await GameEngine.SupportsAsync(version, loader, ct))
            throw new InvalidDataException($"Для Minecraft {version} недоступен загрузчик {loader}.");
        if (!Path.IsPathFullyQualified(folder) || folder.StartsWith(@"\\") || folder.StartsWith("//"))
            throw new InvalidDataException("Выбери локальную папку сборки.");
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (Directory.GetParent(root) is null || string.IsNullOrWhiteSpace(version) || version.Length > 90)
            throw new InvalidDataException("Выбери версию игры и отдельную папку сборки.");
        if (kind == "datapack" && !File.Exists(Path.Combine(root, "level.dat")))
            throw new InvalidDataException("Для датапака выбери папку мира с файлом level.dat.");
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(async () =>
            {
                var plan = new Plan(root, version, loader, progress, ct);
                var main = await plan.Resolve(Id(projectId), kind, selectedVersion);
                if (kind == "shader")
                    await plan.Resolve(Iris, "mod");
                await plan.Commit();
                installedMods?.AddRange(plan.ModIds());
                return Path.GetFileName(main.Target);
            }, ct).ConfigureAwait(false);
        }
        finally { Gate.Release(); }
    }

    internal static async Task<string[]> Batch(Pack pack, string[] ids, IProgress<string> progress, CancellationToken ct)
    {
        if (pack.Kind == "vanilla" || !await GameEngine.SupportsAsync(pack.Version, pack.Kind, ct))
            throw new InvalidDataException("Выбери сборку с загрузчиком модов.");
        await Gate.WaitAsync(ct);
        try
        {
            var plan = new Plan(pack.Folder, pack.Version, pack.Kind, progress, ct);
            foreach (var project in ids.Distinct()) await plan.Resolve(Id(project), "mod");
            await plan.Commit();
            return plan.ModIds().ToArray();
        }
        finally { Gate.Release(); }
    }
    internal static string? ReadMod(string path, Pack p) =>
        new Plan(p.Folder, p.Version, p.Kind, new Progress<string>(), default).JarId(path);

    sealed record Dependency(string? project_id, string? version_id, string dependency_type);
    sealed record Asset(string filename, string url, bool primary, long size, Dictionary<string, string> hashes)
    {
        public string Digest => hashes.GetValueOrDefault("sha512")?.ToLowerInvariant() ?? "";
    }
    sealed record Release(string id, string project_id, string version_type, DateTimeOffset date_published,
        string[] loaders, string[] game_versions, Dependency[] dependencies, Asset[] files);
    sealed record Item(Release Release, Asset Asset, string Target, bool Exists);
    sealed record LocalFile(string Path, long Size);

    internal sealed record ModChoice(string Id, string Filename, string Channel, long Size, int Required, string[] RequiredProjects);
    static Asset Primary(Release v, string kind) =>
        v.files.Where(f => f.filename.EndsWith(Extension(kind), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.primary).First();

    internal static async Task<ModChoice[]> Choices(string project, string game, string loader, CancellationToken ct)
    {
        if (loader == "vanilla" || !await GameEngine.SupportsAsync(game, loader, ct)) return [];
        var plan = new Plan("", game, loader, new Progress<string>(), ct);
        var releases = await plan.Versions(Id(project), "mod");
        return releases.Select(v =>
        {
            var f = Primary(v, "mod");
            return new ModChoice(v.id, f.filename, v.version_type, f.size, v.dependencies.Count(d => d.dependency_type == "required"),v.dependencies.Where(d=>d.dependency_type=="required" && d.project_id!=null).Select(d=>d.project_id!).Distinct().ToArray());
        }).ToArray();
    }

    internal sealed record Recommendation(string Project,string Filename,long Size,int Dependencies);
    internal static async Task<Recommendation?> Recommend(string slug,string game,string loader,CancellationToken ct)
    {
        var plan=new Plan("",game,loader,new Progress<string>(),ct);
        var release=(await plan.Versions(Id(slug),"mod")).FirstOrDefault();
        if(release==null)return null;
        var file=Primary(release,"mod");
        Validate(release,file,"mod");
        return new Recommendation(release.project_id,file.filename,file.size,release.dependencies.Count(d=>d.dependency_type=="required"));
    }

    static string Id(string value) =>
        Regex.IsMatch(value, @"\A[A-Za-z0-9_-]{1,128}\z") ? value
        : throw new InvalidDataException("Неверный идентификатор проекта Modrinth.");

    static string Subdir(string kind) => kind switch
    {
        "mod" => "mods",
        "shader" => "shaderpacks",
        "resourcepack" => "resourcepacks",
        _ => "datapacks"
    };
    static string PlatformFor(string kind, string loader) => kind switch
    {
        "mod" => loader,
        "shader" => "iris",
        "resourcepack" => "minecraft",
        _ => "datapack"
    };
    static string Extension(string kind) => kind == "mod" ? ".jar" : ".zip";
    static void CheckLocal(string path)
    {
        // Never follow a junction out of an instance or write through a link.
        for (string? p = path; p != null; p = Path.GetDirectoryName(p))
            if ((Directory.Exists(p) || File.Exists(p)) && File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Путь к дополнениям содержит ссылку. Выбери обычную локальную папку.");
    }
    static void Validate(Release release, Asset file, string kind)
    {
        string name = file.filename;
        if (name.Length is < 5 or > 220 || name.Trim() != name || Path.GetFileName(name) != name ||
            name.Contains('/') || name.Contains('\\') || name.Contains(':') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])\s*\.", RegexOptions.IgnoreCase) ||
            !name.EndsWith(Extension(kind), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Не удалось проверить имя файла Modrinth.");
        if (file.size is <= 0 or > MaxFile || !Regex.IsMatch(file.Digest, @"\A[0-9a-f]{128}\z") ||
            !Uri.TryCreate(file.url, UriKind.Absolute, out var u) || u.Scheme != "https" ||
            u.Host != "cdn.modrinth.com" || !u.IsDefaultPort || u.UserInfo.Length != 0 ||
            !u.AbsolutePath.StartsWith("/data/" + Id(release.project_id) + "/", StringComparison.Ordinal))
            throw new InvalidDataException("Не удалось проверить источник, размер или контрольную сумму файла.");
    }
    static void Ensure(HttpResponseMessage r)
    {
        if (r.StatusCode == HttpStatusCode.TooManyRequests)
            throw new HttpRequestException("Лимит Modrinth. Подожди минуту и попробуй снова.");
        if (r.StatusCode == HttpStatusCode.NotFound)
            throw new HttpRequestException("Такой файл или проект больше не доступен на Modrinth.");
        if (!r.IsSuccessStatusCode)
            throw new HttpRequestException($"Modrinth вернул ошибку {(int)r.StatusCode}.");
    }

    public static async Task<string> Updates(string root, string game, string loader, string[] projects, IProgress<(string Text, double Percent)> progress, CancellationToken cancel)
    {
        int found = 0;
        var newer = new List<string>();
        var plan = new Plan(root, game, loader, new Progress<string>(), cancel);
        for (int i = 0; i < projects.Length; i++)
        {
            cancel.ThrowIfCancellationRequested();
            if (i > 0 && i % 100 == 0) plan = new Plan(root, game, loader, new Progress<string>(), cancel);
            progress.Report(($"Проверка модов  /  {i + 1} из {projects.Length}", 100d * i / projects.Length));
            var name = await plan.Update(projects[i]);
            if (name != null) found++;
            if (!string.IsNullOrEmpty(name)) newer.Add(name);
        }
        return $"Проверено активных модов  /  {found} из {projects.Length}\nНовых стабильных версий  /  {newer.Count}\n\n" + string.Join("\n", newer) + "\n\nФайлы сборки не изменены.";
    }
    internal static async Task<string> Apply(Pack p, string[] projects, IProgress<string> progress, List<string> tracked, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var plan = new Plan(p.Folder, p.Version, p.Kind, progress, ct);
            var result = await plan.ApplyUpdates(projects);
            tracked.AddRange(plan.ModIds());
            return result;
        }
        finally { Gate.Release(); }
    }
    sealed class Plan(string root, string game, string loader, IProgress<string> progress, CancellationToken ct)
    {
        readonly Dictionary<string, Item> chosen = new();
        readonly Dictionary<string, List<LocalFile>> local = new();
        readonly Dictionary<string, string> digests = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<(string, string), Release[]> index = new();
        readonly HashSet<Dependency> exclusions = new();
        string Platform(string kind) => PlatformFor(kind, loader);
        int requests;

        async Task<T> Read<T>(string query) where T : class
        {
            if (++requests > 120)
                throw new InvalidDataException("Слишком много зависимостей для одной установки.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            using var response = await Http.GetAsync("https://api.modrinth.com/v2/" + query,
                HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            Ensure(response);
            await response.Content.LoadIntoBufferAsync(16 * 1024 * 1024, timeout.Token);
            return JsonSerializer.Deserialize<T>(await response.Content.ReadAsByteArrayAsync(timeout.Token))
                ?? throw new InvalidDataException("Пустой ответ каталога Modrinth.");
        }
        bool Fits(Release v, string kind) => v.game_versions.Contains(game) &&
            v.loaders.Contains(Platform(kind)) && v.files.Any(f => f.filename.EndsWith(Extension(kind), StringComparison.OrdinalIgnoreCase));

        public async Task<Release[]> Versions(string id, string kind)
        {
            if (index.TryGetValue((id, kind), out var cached))
                return cached;
            static string Filter(string s) => Uri.EscapeDataString(JsonSerializer.Serialize(new[] { s }));
            var data = await Read<Release[]>($"project/{Id(id)}/version?loaders={Filter(Platform(kind))}&game_versions={Filter(game)}");
            var options = data.Where(v => Fits(v, kind))
                .OrderBy(v => v.version_type switch { "release" => 0, "beta" => 1, _ => 2 })
                .ThenByDescending(v => v.date_published).ToArray();
            return index[(id, kind)] = options;
        }

        List<LocalFile> Local(string kind)
        {
            if (local.TryGetValue(kind, out var known))
                return known;
            var dir = Path.Combine(root, Subdir(kind));
            CheckLocal(dir);
            List<LocalFile> files = [];
            if (Directory.Exists(dir))
                foreach (var path in Directory.EnumerateFiles(dir, "*" + Extension(kind)))
                {
                    ct.ThrowIfCancellationRequested();
                    CheckLocal(path);
                    files.Add(new LocalFile(path, new FileInfo(path).Length));
                }
            return local[kind] = files;
        }
        async Task<string?> Existing(Asset asset, string kind)
        {
            foreach (var file in Local(kind).Where(f => f.Size == asset.size))
            {
                if (!digests.TryGetValue(file.Path, out string? hash))
                {
                    using var stream = File.OpenRead(file.Path);
                    hash = Convert.ToHexStringLower(await SHA512.HashDataAsync(stream, ct));
                    digests[file.Path] = hash;
                }
                if (hash == asset.Digest)
                    return file.Path;
            }
            return null;
        }
        async Task<Release?> Installed(IEnumerable<Release> choices, string kind)
        {
            foreach (var release in choices)
                foreach (var file in release.files.Where(f => f.filename.EndsWith(Extension(kind), StringComparison.OrdinalIgnoreCase)))
                    if (await Existing(file, kind) != null)
                        return release;
            return null;
        }
        public IEnumerable<string> ModIds() => chosen.Values.Where(i => i.Asset.filename.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)).Select(i => i.Release.project_id);
        readonly Dictionary<string, string> replacements = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> pins = new();
        public async Task<string> ApplyUpdates(string[] projects)
        {
            foreach (var project in projects.Distinct())
            {
                var options = await Versions(project, "mod");
                var existing = await Installed(options, "mod");
                if (existing == null) continue;
                var next = options.FirstOrDefault(x => x.version_type == "release" && x.date_published > existing.date_published);
                if (next == null) continue;
                foreach (var asset in existing.files)
                    if (await Existing(asset, "mod") is { } path) { replacements.Add(path, asset.Digest); pins.Add(project, next.id); break; }
            }
            if (pins.Count == 0) return "Новых стабильных версий для распознанных модов нет.";
            foreach (var project in pins.Keys) await Resolve(project, "mod");
            await Commit();
            return "Обновлено модов: " + pins.Count + "\nПредыдущие файлы сохранены в папке сборки, в .8to1-history.";
        }
        public async Task<string?> Update(string project)
        {
            var options = await Versions(project, "mod");
            var installed = await Installed(options, "mod");
            if (installed == null) return null;
            var latest = options.FirstOrDefault(x => x.version_type == "release" && x.date_published > installed.date_published);
            return latest == null ? "" : latest.files.First(f => f.filename.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)).filename;
        }
        public async Task<Item> Resolve(string project, string kind, string? pin = null)
        {
            ct.ThrowIfCancellationRequested();
            if (kind == "mod" && loader == "vanilla")
                throw new InvalidDataException("Для зависимости нужен загрузчик модов.");
            if (pins.TryGetValue(project, out var requested))
            {
                if (pin != null && pin != requested) throw new InvalidDataException("Для зависимости требуется другая версия. Изменения отменены.");
                pin = requested;
            }
            if (chosen.TryGetValue(project, out var prior))
                return pin == null || prior.Release.id == pin ? prior :
                    throw new InvalidDataException($"Разным дополнениям нужны разные версии {prior.Asset.filename}.");
            if (chosen.Count >= 48)
                throw new InvalidDataException("Слишком много обязательных дополнений.");
            progress.Report($"Проверка совместимости с {game} · {chosen.Count + 1}");
            var choices = await Versions(project, kind);
            Release? installed = await Installed(choices, kind);
            Release? v = pin == null ? installed ?? choices.FirstOrDefault() :
                choices.FirstOrDefault(x => x.id == pin) ?? await Read<Release>("version/" + Id(pin));
            if (v == null || !Fits(v, kind) || (pin != null && (v.project_id != project || v.id != pin)))
                throw new InvalidDataException($"Нет совместимой версии для {game} ({Platform(kind)}).");
            if (installed != null && installed.id != v.id && !pins.ContainsKey(project))
                throw new InvalidDataException($"Конфликт версий с {installed.files.First().filename}. Используй отдельную сборку.");
            var asset = Primary(v, kind);
            Validate(v, asset, kind);
            string? existing = await Existing(asset, kind);
            string path = existing ?? Path.Combine(root, Subdir(kind), asset.filename);
            if (kind == "mod" && existing == null && choices.SelectMany(r => r.files)
                .Any(f => Path.GetFileName(f.filename) == f.filename && !f.filename.Contains(':') && File.Exists(Path.Combine(root, "mods", f.filename + ".disabled"))))
                throw new InvalidDataException($"Для {asset.filename} уже есть отключённая версия. Включи его в разделе «Мои сборки».");
            if ((existing == null && !replacements.ContainsKey(path) && (File.Exists(path) || Directory.Exists(path))) ||
                chosen.Values.Any(i => i.Target.Equals(path, StringComparison.OrdinalIgnoreCase)))
                throw new IOException($"Файл {asset.filename} уже занят. Изменения не внесены.");
            var item = new Item(v, asset, path, existing != null);
            chosen.Add(v.project_id, item);
            foreach (var dep in v.dependencies.Where(d => d.dependency_type == "incompatible"))
                exclusions.Add(dep);
            foreach (var dep in v.dependencies.Where(d => d.dependency_type == "required").OrderBy(d => d.version_id == null))
            {
                string? id = dep.project_id;
                if (id == null && dep.version_id != null)
                    id = (await Read<Release>("version/" + Id(dep.version_id))).project_id;
                if (id == null)
                    throw new InvalidDataException($"Не указана обязательная зависимость {asset.filename}.");
                // Modrinth treats datapacks as mods. Keep them inside the selected world.
                string depKind = kind switch
                {
                    "shader" => "mod",
                    _ => kind
                };
                if (depKind != "datapack" && (await Versions(id, depKind)).Length == 0)
                    depKind = depKind == "mod" ? "resourcepack" : "mod";
                try { await Resolve(id, depKind, dep.version_id); }
                catch (InvalidDataException ex) { throw new InvalidDataException($"Для {asset.filename} нужна зависимость {id}. " + ex.Message, ex); }
            }
            if (v.project_id == Iris && !chosen.ContainsKey(Sodium))
                await Resolve(Sodium, "mod");
            return item;
        }

        async Task CheckExclusions()
        {
            foreach (var d in exclusions)
            {
                var id = d.project_id;
                if (id == null && d.version_id != null)
                    id = (await Read<Release>("version/" + Id(d.version_id))).project_id;
                if (id == null)
                    continue;
                bool Match(Release r) => d.version_id == null || r.id == d.version_id;
                if (chosen.TryGetValue(id, out var i) && Match(i.Release))
                    throw new InvalidDataException($"Обнаружена несовместимость с {i.Asset.filename}.");
                if (Local("mod").Count == 0)
                    continue;
                var existing = await Installed((await Versions(id, "mod")).Where(Match), "mod");
                if (existing != null)
                    throw new InvalidDataException($"Конфликт с {existing.files.First().filename}.");
            }
        }

        ContentFile Describe(Item i) => new(Path.GetRelativePath(root, i.Target).Replace('\\', '/'),
            i.Asset.hashes, [i.Asset.url], i.Asset.size);
        Task Download(Item i, string dest, int number, int count) =>
            ContentFiles.FetchResumable(Describe(i), dest, Path.Combine(root,".8to1-downloads"), pc => progress.Report($"{number}/{count} · {pc}% · {i.Asset.filename}"), ct);

        // Inspect only the bounded manifest. Never unpack or execute downloaded code.
        public string? JarId(string path)
        {
            try
            {
                using var zip = ZipFile.OpenRead(path);
                if (loader is "forge" or "neoforge")
                {
                    if(loader=="forge" && Version.TryParse(game,out var old) && old<new Version(1,13) &&
                        zip.GetEntry("mcmod.info") is {Length:>0 and <=1048576} legacy)
                    {
                        using var info=new StreamReader(legacy.Open());
                        var matchId=Regex.Match(info.ReadToEnd(),@"(?i)""modid""\s*:\s*""([a-z0-9_.-]{1,100})""");
                        if(matchId.Success)return matchId.Groups[1].Value.ToLowerInvariant();
                    }
                    if(loader=="forge" && zip.GetEntry("META-INF/services/cpw.mods.modlauncher.api.ITransformationService") is {Length:>0 and <=4096} &&
                        zip.GetEntry("io/github/lxgaming/mixin/launch/MixinBootstrap.class") is {Length:>0})return "library:mixinbootstrap";
                    var toml = zip.GetEntry(loader == "forge" ? "META-INF/mods.toml" : "META-INF/neoforge.mods.toml");
                    if (toml == null && loader == "neoforge" && Version.TryParse(game, out var mc) && mc < new Version(1, 20, 5))
                        toml = zip.GetEntry("META-INF/mods.toml");
                    if (toml == null && zip.GetEntry("META-INF/MANIFEST.MF") is { Length: > 0 and <= 1048576 } mf)
                    {
                        using var lines = new StreamReader(mf.Open());
                        var content = lines.ReadToEnd();
                        if (Regex.IsMatch(content, @"(?im)^FMLModType:\s*(?:GAMELIBRARY|LIBRARY)\s*$"))
                        {
                            var module = Regex.Match(content, @"(?im)^Automatic-Module-Name:\s*([\w.]+)\s*$");
                            if (module.Success) return "module:" + module.Groups[1].Value;
                        }
                    }
                    if(toml==null && zip.GetEntry("META-INF/jar-jar/CustomSkinLoader-Common.jar")!=null &&
                        zip.GetEntry("META-INF/services/"+(loader=="forge"?"net.minecraftforge.forgespi.locating.IModLocator":"net.neoforged.neoforgespi.locating.IModFileCandidateLocator"))!=null)
                        return "customskinloader";
                    if (toml is not { Length: > 0 and <= 1048576 }) return null;
                    using var reader = new StreamReader(toml.Open());
                    var match = Regex.Match(reader.ReadToEnd(), """(?m)^\s*modId\s*=\s*["']([a-z][a-z0-9_]{1,63})["']""");
                    return match.Success ? match.Groups[1].Value : null;
                }
                if (zip.GetEntry("fabric.mod.json") is not { Length: > 0 and <= 1048576 } manifest)
                    return null;
                using var input = manifest.Open();
                using var doc = JsonDocument.Parse(input, new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });
                return doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String
                    ? id.GetString() : null;
            }
            catch (Exception e) when (e is InvalidDataException or JsonException) { return null; }
        }

        public async Task Commit()
        {
            await CheckExclusions();
            var downloads = chosen.Values.Where(i => !i.Exists).Reverse().ToArray();
            if (downloads.Sum(i => i.Asset.size) > 1024L * 1024 * 1024)
                throw new InvalidDataException("Суммарный размер дополнений превышает 1 ГБ.");
            var stages = new List<(string Temp, string Target)>();
            var moved = new List<string>();
            var saved = new Dictionary<string, string>();
            var jarIds = new HashSet<string>();
            if (downloads.Any(i => i.Target.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)))
                foreach (var localFile in Local("mod"))
                    if (!replacements.ContainsKey(localFile.Path) && JarId(localFile.Path) is string id)
                        jarIds.Add(id);
            try
            {
                foreach (var item in downloads)
                {
                    ct.ThrowIfCancellationRequested();
                    string dir = Path.GetDirectoryName(item.Target)!;
                    CheckLocal(dir);
                    Directory.CreateDirectory(dir);
                    string temp = Path.Combine(dir, ".8to1-" + Guid.NewGuid().ToString("N") + ".part");
                    stages.Add((temp,item.Target));
                    await Download(item,temp,stages.Count,downloads.Length);
                    if (item.Target.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                    {
                        var id = JarId(temp) ?? throw new InvalidDataException($"В {item.Asset.filename} нет описания мода для {loader}.");
                        if (!jarIds.Add(id))
                            throw new InvalidDataException($"Мод {id} уже есть в другой версии. Выбери отдельную сборку.");
                    }
                }
                ct.ThrowIfCancellationRequested();
                var backup = Path.Combine(root, ".8to1-history", DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6]);
                foreach (var pair in replacements)
                {
                    ct.ThrowIfCancellationRequested();
                    CheckLocal(pair.Key); CheckLocal(backup);
                    using (var input = File.OpenRead(pair.Key))
                        if (Convert.ToHexStringLower(await SHA512.HashDataAsync(input, ct)) != pair.Value)
                            throw new IOException("Состав сборки изменился. Повтори проверку.");
                    Directory.CreateDirectory(backup);
                    var dest = Path.Combine(backup, Path.GetFileName(pair.Key));
                    File.Move(pair.Key, dest);
                    saved.Add(pair.Key, dest);
                }
                foreach (var stage in stages)
                {
                    CheckLocal(stage.Temp);
                    File.Move(stage.Temp, stage.Target, overwrite: false);
                    moved.Add(stage.Target);
                }
                if (chosen.Values.Any(i => !i.Target.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(Path.GetDirectoryName(i.Target)) != "datapacks"))
                    ContentFiles.Record(root, chosen.Values.Select(Describe), saved.Keys.Select(s => Path.GetRelativePath(root, s).Replace('\\', '/')));
            }
            catch
            {
                foreach (var path in moved)
                    Cleanup(path);
                foreach (var pair in saved) File.Move(pair.Value, pair.Key);
                throw;
            }
            finally { foreach (var stage in stages) Cleanup(stage.Temp); }
            progress.Report(downloads.Length == 0 ? "Уже установлено" : $"Установлено файлов: {downloads.Length}");
        }
        static void Cleanup(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
