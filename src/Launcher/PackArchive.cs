using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace LauncherLab;

internal static class PackArchive
{
    internal sealed record Index(int formatVersion, string game, string name, string versionId, Dictionary<string, string> dependencies, ContentFile[] files);
    internal sealed record Result(Pack Pack, List<string> Projects, int Count);
    static readonly string[] Paths = { "mods/", "resourcepacks/", "shaderpacks/" };
    internal static string Safe(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || relative.Length > 230 || relative.Contains('\\') || Path.IsPathRooted(relative))
            throw new InvalidDataException("Недопустимый путь в архиве.");
        foreach (var part in relative.Split('/'))
        {
            if (part.Length == 0 || part.Trim() != part || part.EndsWith('.') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])\s*(\.|$)", RegexOptions.IgnoreCase))
                throw new InvalidDataException("Некорректное имя файла в архиве.");
        }
        var full = Path.GetFullPath(Path.Combine(root, relative));
        if (!full.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Файл выходит за пределы сборки.");
        return full;
    }
    static string Target(string folder, string path)
    {
        string target = Safe(folder, path);
        if (path is "options.txt" or "servers.dat") return target;
        if (Paths.Any(p => path.StartsWith(p, StringComparison.Ordinal)) && path.Count(c => c == '/') == 1
           && path.EndsWith(path.StartsWith("mods/") ? ".jar" : ".zip", StringComparison.OrdinalIgnoreCase)) return target;
        if ((path.StartsWith("config/") || path.StartsWith("defaultconfigs/")) &&
            Regex.IsMatch(path, @"\.(json5?|toml|cfg|txt|properties|yml|yaml|conf|xml|ini|png|lang|dat|snbt|jsonc|nbt|csv)$", RegexOptions.IgnoreCase)) return target;
        throw new InvalidDataException("Этот файл не поддерживается при импорте: " + path);
    }
    internal static void PlainDirectory(string path)
    {
        for (var d = new DirectoryInfo(path); d != null; d = d.Parent)
            if (d.Exists && d.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Ссылка в папке сборки.");
    }
    internal static async Task Extract(ZipArchiveEntry entry, string target, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using var input = entry.Open();
        using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        byte[] buffer = new byte[65536];
        int n;
        while ((n = await input.ReadAsync(buffer, ct)) > 0)
        {
            if (output.Length + n > entry.Length) throw new InvalidDataException("Неверная длина файла в архиве.");
            await output.WriteAsync(buffer.AsMemory(0, n), ct);
        }
        if (output.Length != entry.Length) throw new InvalidDataException("Файл в архиве обрезан.");
    }
    internal static async Task<Result> Import(string source, string library, IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        using var archive = ZipFile.OpenRead(source);
        var header = archive.GetEntry("modrinth.index.json");
        if (header is not { Length: > 0 and <= 8388608 } || archive.Entries.Count > 12000)
            throw new InvalidDataException("Нужен архив .mrpack с файлом modrinth.index.json.");
        using var stream = header.Open();
        var index = await JsonSerializer.DeserializeAsync<Index>(stream, cancellationToken: ct);
        if (index is not { game: "minecraft", formatVersion: 1, files.Length: <= 2000, dependencies: not null } ||
          string.IsNullOrWhiteSpace(index.name) || index.name.Any(char.IsControl) ||
          !index.dependencies.TryGetValue("minecraft", out string? game) || !Regex.IsMatch(game, @"^[a-zA-Z0-9][a-zA-Z0-9._-]{0,64}$") || game.Contains(".."))
            throw new InvalidDataException("Неподдерживаемый манифест сборки.");
        var keys = index.dependencies.Keys.Where(k => k != "minecraft").ToArray();
        if (keys.Length > 1) throw new InvalidDataException("Несколько загрузчиков в одной сборке не поддерживаются.");
        string kind = keys.FirstOrDefault() switch { null => "vanilla", "fabric-loader" => "fabric", "forge" => "forge", "neoforge" => "neoforge", _ => throw new InvalidDataException("Неизвестный загрузчик в сборке.") };
        string build = keys.Length == 0 ? "" : index.dependencies[keys[0]];
        if (!await GameEngine.SupportsAsync(game, kind, ct) || kind != "vanilla" && !Regex.IsMatch(build, @"\A[0-9]+(\.[0-9]+){1,4}([+-][A-Za-z0-9.]+)?\z"))
            throw new InvalidDataException($"Для Minecraft {game} не поддерживается загрузчик {kind} или его версия.");
        void CheckContent(string path)
        {
            if (GameEngine.IsHistorical(game) && Paths.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Дополнения для {game} из этого архива не поддерживаются.");
        }
        string id = Guid.NewGuid().ToString("N");
        string folder = Path.Combine(library, "instances", id);
        string temporary = folder + ".partial";
        PlainDirectory(temporary);
        if (Directory.Exists(temporary) || Directory.Exists(folder)) throw new IOException("Папка импорта занята.");
        var files = new Dictionary<string, ContentFile>(StringComparer.OrdinalIgnoreCase);
        var overrides = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        bool SkipGeneratedCache(string path)
        {
            if (path?.StartsWith("config/Geyser-Fabric/cache/", StringComparison.OrdinalIgnoreCase) != true) return false;
            Safe(temporary, path);
            return true;
        }
        long total = 0;
        foreach (var file in index.files)
        {
            ct.ThrowIfCancellationRequested();
            if (file.env?.GetValueOrDefault("client") is "unsupported" or "optional") continue;
            if (SkipGeneratedCache(file.path)) continue;
            Target(temporary, file.path);
            CheckContent(file.path);
            if (!files.TryAdd(file.path, file) || file.Source == "" || file.fileSize is < 1 or > ContentFiles.Max || !Regex.IsMatch(file.Digest, @"^[a-f0-9]{128}$"))
                throw new InvalidDataException("Дубликат или нет поддерживаемого файла на CDN Modrinth: " + file.path);
            total += file.fileSize;
        }
        foreach (string prefix in new[] { "overrides/", "client-overrides/" })
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries.Where(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal) && e.Name != ""))
            {
                string path = entry.FullName[prefix.Length..];
                if (SkipGeneratedCache(path)) continue;
                Target(temporary, path);
                CheckContent(path);
                if (!paths.Add(path) || entry.Length > ContentFiles.Max || ((entry.ExternalAttributes >> 16) & 0xf000) == 0xa000)
                    throw new InvalidDataException("Недопустимый файл в overrides.");
                files.Remove(path);
                overrides[path] = entry;
                total += entry.Length;
            }
        }
        if (total > 4L * 1024 * 1024 * 1024) throw new InvalidDataException("Содержимое сборки превышает 4 ГБ.");
        var cache = Path.Combine(library, ".8to1-downloads");
        PlainDirectory(cache);
        Directory.CreateDirectory(cache);
        Directory.CreateDirectory(temporary);
        try
        {
            int done = 0, count = files.Count + overrides.Count;
            foreach (var file in files.Values)
            {
                await TransferMeter.Wait(ct);
                string target = Target(temporary, file.path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string cached = Path.Combine(cache, file.Digest + ".part");
                if (File.Exists(cached) && File.GetAttributes(cached).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException("Ссылка в кэше загрузок.");
                bool ready = false;
                if (File.Exists(cached) && new FileInfo(cached).Length == file.fileSize)
                {
                    using var saved = File.OpenRead(cached);
                    ready = Convert.ToHexStringLower(await SHA512.HashDataAsync(saved, ct)) == file.Digest;
                }
                if (!ready)
                {
                    File.Delete(cached);
                    await ContentFiles.FetchResumable(file,cached,cache, pc => progress.Report(($"{done + 1}/{count}  /  {file.path}", (100d * done + pc) / count)), ct);
                }
                File.Copy(cached, target, false);
                using (var copy = File.OpenRead(target))
                    if (Convert.ToHexStringLower(await SHA512.HashDataAsync(copy, ct)) != file.Digest)
                        throw new InvalidDataException("Ошибка проверки файла сборки.");
                done++;
            }
            foreach (var pair in overrides)
            {
                ct.ThrowIfCancellationRequested();
                await TransferMeter.Wait(ct);
                await Extract(pair.Value, Target(temporary, pair.Key), ct);
                if (++done % 20 == 0) progress.Report(($"Настройки  /  {done} из {count}", 100d * done / count));
            }
            var pack = new Pack(index.name[..Math.Min(50, index.name.Length)], game, folder, "", kind == "fabric", id, kind, build);
            ContentFiles.Record(temporary, files.Values);
            ct.ThrowIfCancellationRequested();
            Directory.Move(temporary, folder);
            foreach (var file in files.Values)
                try { File.Delete(Path.Combine(cache, file.Digest + ".part")); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return new(pack, files.Values.Where(f => f.path.StartsWith("mods/")).Select(f => f.Project).Distinct().ToList(), count);
        }
        finally { if (Directory.Exists(temporary)) Directory.Delete(temporary, true); }
    }

    internal static bool NetworkHelper(string key) =>
        key.StartsWith("mods/8to1-invite-lan",StringComparison.OrdinalIgnoreCase)&&key.EndsWith("-2.0.jar",StringComparison.OrdinalIgnoreCase)
        || key is "mods/8to1-invite-fabric-26.4.1.jar" or "mods/8to1-invite-1.0.jar" or "mods/lanserverproperties-1.0.jar";

    internal static async Task<string> Export(Pack p, string destination, CancellationToken ct)
    {
        string loader = GameEngine.Pinned(p);
        if (p.Kind != "vanilla" && string.IsNullOrEmpty(loader)) throw new InvalidOperationException("Сначала установи игру для определения версии загрузчика.");
        var deps = new Dictionary<string, string> { { "minecraft", p.Version } };
        if (p.Kind != "vanilla") deps[p.Kind == "fabric" ? "fabric-loader" : p.Kind] = loader;
        var known = ContentFiles.Read(p.Folder).ToDictionary(f => f.path, StringComparer.OrdinalIgnoreCase);
        var items = new List<ContentFile>();
        foreach (string prefix in Paths)
        {
            var dir = Path.Combine(p.Folder, prefix);
            if (!Directory.Exists(dir)) continue;
            PlainDirectory(dir);
            foreach (var file in Directory.EnumerateFiles(dir).Where(f => f.EndsWith(prefix == "mods/" ? ".jar" : ".zip", StringComparison.OrdinalIgnoreCase)))
            {
                string key = prefix + Path.GetFileName(file);
                if(NetworkHelper(key))continue;
                if (!known.TryGetValue(key, out var item) || item.Source == "" || item.fileSize != new FileInfo(file).Length || File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))
                    throw new InvalidDataException("Нет ссылки Modrinth для " + key + ". Установи дополнение через каталог 8to1.");
                using var input = File.OpenRead(file);
                if (Convert.ToHexStringLower(await SHA512.HashDataAsync(input, ct)) != item.Digest) throw new IOException("Изменён файл " + key);
                input.Position = 0;
                var hash = Convert.ToHexStringLower(await SHA1.HashDataAsync(input, ct));
                items.Add(new(key, new() { { "sha1", hash }, { "sha512", item.Digest } }, [item.Source], item.fileSize));
            }
        }
        var manifest = new Index(1, "minecraft", p.Name, "1.0", deps, items.OrderBy(x=>x.path,StringComparer.Ordinal).ToArray());
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
            {
                var entry=archive.CreateEntry("modrinth.index.json");
                entry.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
                using var stream=entry.Open();
                await JsonSerializer.SerializeAsync(stream, manifest, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }, ct);
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp, destination, false);
            return $"Экспортировано дополнений: {items.Count}\n" + destination;
        }
        finally { File.Delete(temp); }
    }
}
