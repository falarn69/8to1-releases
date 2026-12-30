using CmlLib.Core;
using CmlLib.Core.Version;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Net.Http;
namespace LauncherLab;

internal static partial class GameEngine
{
    const string ForgeMaven = "https://maven.minecraftforge.net/net/minecraftforge/forge/";
    const string NeoMaven = "https://maven.neoforged.net/releases/net/neoforged/neoforge/";
    internal static bool Supports(string game, string loader)
    {
        if (loader == "vanilla") return true;
        if (loader == "fabric") return !IsHistorical(game) && FabricGames.Contains(game);
        if (!System.Version.TryParse(game, out var v) || v < new System.Version(1, 6, 1)) return false;
        return loader switch
        {
            "forge" => ForgeBuilds(game).Any(),
            "neoforge" => v >= new System.Version(1, 20, 2) && NeoBuilds(game).Any(),
            _ => false
        };
    }
    static string ReadCatalog(string name)
    {
        using var reader = new StreamReader(typeof(GameEngine).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
    static volatile Dictionary<string, string> Promos = JsonSerializer.Deserialize<Dictionary<string, string>>(ReadCatalog("ForgePromos.json"))!;
    static volatile string[] NeoReleases = ReadCatalog("NeoVersions.txt").Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    static volatile Dictionary<string,string[]> ForgeCatalog=ForgeIndex(ReadCatalog("ForgeVersions.txt").Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries));
    static volatile string[] FabricReleases=ReadCatalog("FabricLoaders.txt").Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries);
    static Dictionary<string,string[]> ForgeIndex(IEnumerable<string> versions) => versions
        .Where(x=>Regex.IsMatch(x,@"\A\d+(?:\.\d+){1,2}-\d+(?:\.\d+){1,3}(?:-[a-zA-Z0-9.]+)?\z") && !x.Contains("..") && System.Version.TryParse(x.Split('-')[1],out _))
        .GroupBy(x=>x.Split('-')[0]).ToDictionary(g=>g.Key,g=>g.Select(x=>x[(g.Key.Length+1)..]).Distinct().OrderByDescending(x=>System.Version.Parse(x.Split('-')[0])).ToArray());
    internal static string? Recommended(string game)=>Promos.GetValueOrDefault(game+"-recommended");
    internal static string? Latest(string game)=>Promos.GetValueOrDefault(game+"-latest");
    static async Task RefreshBuilds()
    {
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try{
            var xml=XDocument.Parse(await Http.GetStringAsync(ForgeMaven+"maven-metadata.xml",limit.Token).ConfigureAwait(false));
            ForgeCatalog=ForgeIndex(xml.Descendants("version").Select(x=>x.Value).Concat(ForgeCatalog.SelectMany(k=>k.Value.Select(b=>k.Key+"-"+b))));
        }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or System.Xml.XmlException or IOException){}
        try{
            using var doc=JsonDocument.Parse(await Http.GetStringAsync("https://meta.fabricmc.net/v2/versions/loader",limit.Token).ConfigureAwait(false));
            FabricReleases=doc.RootElement.EnumerateArray().Select(x=>x.GetProperty("version").ToString())
                .Where(x=>Regex.IsMatch(x,@"^\d+(\.\d+){2,3}([+-][A-Za-z0-9.-]+)?$")).Union(FabricReleases).ToArray();
        }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or JsonException or IOException or InvalidOperationException or KeyNotFoundException){}
    }
    static readonly Lazy<Task> CatalogRefresh = new(() => Task.WhenAll(RefreshCatalog(true), RefreshCatalog(false), RefreshBuilds()));
    internal static Task RefreshLoaders() => CatalogRefresh.Value;
    static async Task RefreshCatalog(bool forge)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        try
        {
            if (forge)
            {
                var json = await Http.GetStringAsync("https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json", limit.Token).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(json);
                var updated = new Dictionary<string, string>(Promos);
                foreach (var item in doc.RootElement.GetProperty("promos").EnumerateObject())
                    if (item.Value.ValueKind == JsonValueKind.String && Regex.IsMatch(item.Value.GetString()!, @"\A[0-9]+(?:\.[0-9]+){1,4}\z"))
                        updated[item.Name] = item.Value.GetString()!;
                Promos = updated;
            }
            else
            {
                var xml = await Http.GetStringAsync(NeoMaven + "maven-metadata.xml", limit.Token).ConfigureAwait(false);
                var builds = XDocument.Parse(xml).Descendants("version").Select(x => x.Value)
                    .Where(x => Regex.IsMatch(x, @"\A\d+\.\d+\.\d+(\.\d+)?(-beta)?\z") && System.Version.TryParse(x.Split('-')[0], out _));
                NeoReleases = NeoReleases.Union(builds).ToArray();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or JsonException or System.Xml.XmlException or KeyNotFoundException or InvalidOperationException)
        {
            // The embedded snapshots remain usable when a provider is unavailable.
        }
    }
    static IEnumerable<string> ForgeBuilds(string game) =>
        ForgeCatalog.GetValueOrDefault(game,[]).OrderBy(x=>x.Split('-')[0]==Recommended(game)?0:x.Split('-')[0]==Latest(game)?1:2);
    static IEnumerable<string> NeoBuilds(string game)
    {
        var prefix = NeoSeries(game);
        return NeoReleases.Where(x => x.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(x => x.EndsWith("-beta", StringComparison.Ordinal))
            .ThenByDescending(x => System.Version.Parse(x.Split('-')[0]));
    }
    internal static string[] LoaderChoices(string game, string kind)
    {
        if (!Supports(game, kind)) return [];
        if (kind == "forge") return ForgeBuilds(game).ToArray();
        if (kind=="fabric")return FabricReleases.ToArray();
        return kind=="neoforge"?NeoBuilds(game).ToArray():[];
    }
    static string NeoSeries(string game)
    {
        var v = System.Version.Parse(game);
        return (v.Major == 1 ? "" : v.Major + ".") + $"{v.Minor}.{Math.Max(v.Build, 0)}.";
    }
    internal static string Pinned(Pack p)
    {
        if (!string.IsNullOrEmpty(p.LoaderVersion)) return p.LoaderVersion;
        if (p.Kind == "vanilla") return "";
        var pin = Path.Combine(p.Folder, p.Kind == "fabric" ? ".8to1-loader-" + p.Version + ".txt" : ".8to1-" + p.Kind + "-version.txt");
        return File.Exists(pin) ? Token(File.ReadAllText(pin).Trim()) : "";
    }
    static string ResolveForge(string game,string build)
    {
        var list=ForgeCatalog.GetValueOrDefault(game,[]);
        return list.FirstOrDefault(b=>b==build)??list.FirstOrDefault(b=>b.Split('-')[0]==build)
            ??throw new InvalidDataException("Нет такой версии Forge для Minecraft "+game);
    }
    static string PickBuild(Pack p)
    {
        var current = Pinned(p);
        return current.Length > 0 ? current : LoaderChoices(p.Version, p.Kind).First();
    }
    static bool Complete(string file, string library, string game, string id)
    {
        if (!File.Exists(file)) return false;
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            var data = json.RootElement;
            if (data.GetProperty("id").GetString() != id || data.GetProperty("inheritsFrom").GetString() != game) return false;
            foreach (var lib in data.GetProperty("libraries").EnumerateArray())
            {
                if (!lib.TryGetProperty("downloads", out var downloads) || !downloads.TryGetProperty("artifact", out var art)) continue;
                string path = art.GetProperty("path").GetString()!;
                if (path.Contains("..") || Path.IsPathRooted(path)) return false;
                var entry = new FileInfo(Path.Combine(library, path));
                if (!entry.Exists || entry.Length == 0 || (art.TryGetProperty("size", out var size) && size.GetInt64() > 0 && entry.Length != size.GetInt64())) return false;
            }
            return true;
        }
        catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException) { return false; }
    }
    static async Task InstallOfficial(string root, string java, string url, string id, string game,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        var work = Path.Combine(root, "8to1-installers");
        Directory.CreateDirectory(work);
        if (File.GetAttributes(work).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Недопустимая папка установщика.");
        var file = Path.Combine(work, id + "-installer.jar");
        var expected = (await Http.GetStringAsync(url + ".sha256", ct)).Trim();
        await TransferMeter.Wait(ct);
        var bytes = await Http.GetByteArrayAsync(url, ct);
        TransferMeter.Add(bytes.Length);
        await TransferMeter.Wait(ct);
        if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Контрольная сумма установщика не совпадает.");
        using (var archive = new ZipArchive(new MemoryStream(bytes)))
        {
            using var profile = archive.GetEntry("install_profile.json")?.Open() ?? throw new InvalidDataException("Пустой установщик.");
            using var doc = JsonDocument.Parse(profile);
            if(doc.RootElement.TryGetProperty("versionInfo",out _) && url.StartsWith(ForgeMaven,StringComparison.Ordinal))
            {
                await InstallLegacy(archive,doc.RootElement,root,game,id,ct);
                return;
            }
            if (doc.RootElement.GetProperty("minecraft").ToString() != game || doc.RootElement.GetProperty("version").ToString() != id)
                throw new InvalidDataException("Версия установщика не совпадает со сборкой.");
        }
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".part";
        try { await File.WriteAllBytesAsync(temp, bytes, ct); File.Move(temp, file, true); }
        finally { File.Delete(temp); }
        var profiles = Path.Combine(root, "launcher_profiles.json");
        if (!File.Exists(profiles)) await StoreAsync(profiles, "{\"profiles\":{}}", ct);
        if (File.GetAttributes(profiles).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Недопустимая ссылка на профили.");
        var start = new ProcessStartInfo(java)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = work,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in new[] { "-jar", file, "--installClient", root }) start.ArgumentList.Add(arg);
        progress.Report(("Установка " + id + "  /  библиотеки и патчи", 78));
        ct.ThrowIfCancellationRequested();
        var started = DateTime.UtcNow.AddSeconds(-1);
        using var child = Process.Start(start) ?? throw new IOException("Не удалось запустить Java.");
        var stdout = child.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
        var stderr = child.StandardError.BaseStream.CopyToAsync(Stream.Null);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(15));
        try { await child.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            if (!child.HasExited) child.Kill(true);
            await child.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException("Установщик не завершился за 15 минут.");
        }
        await Task.WhenAll(stdout, stderr);
        if (child.ExitCode != 0)
        {
            var log = Path.Combine(work, "installer.log");
            if (File.Exists(log) && File.GetLastWriteTimeUtc(log) >= started &&
                !File.GetAttributes(log).HasFlag(FileAttributes.ReparsePoint))
            {
                using var input = File.OpenRead(log);
                input.Position = Math.Max(0, input.Length - 65536);
                using var reader = new StreamReader(input);
                if (Regex.IsMatch(await reader.ReadToEndAsync(ct), "UnknownHostException|SocketTimeoutException|ConnectException|Connection reset"))
                    throw new HttpRequestException($"Не удалось скачать библиотеки для {id}. Проверь подключение.");
            }
            throw new IOException($"Установщик {id} вернул код {child.ExitCode}. Журнал установки: " + log);
        }
    }

    sealed class PhaseProgress(IProgress<(string Text, double Percent)> sink) : IProgress<(string Text, double Percent)>
    {
        public void Report((string Text, double Percent) value) => sink.Report((value.Text, value.Percent * .68));
    }
    static async Task<(MinecraftLauncher Launcher, IVersion Version)> PreparePack(string root, Pack p,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        if (!await SupportsAsync(p.Version, p.Kind, ct)) throw new InvalidDataException("Эта версия не поддерживается выбранным загрузчиком.");
        if (p.Kind is "fabric" or "vanilla") return await PrepareAsync(root, p.Folder, p.Version, p.Kind == "fabric", p.LoaderVersion, progress, ct);
        string game = Token(p.Version);
        string build = PickBuild(p);
        if(p.Kind=="forge")
        {
            if(!ForgeCatalog.GetValueOrDefault(game,[]).Any(x=>x==build||x.Split('-')[0]==build))
                await RefreshLoaders().WaitAsync(ct);
            build=ResolveForge(game,build);
        }
        if (!Regex.IsMatch(build, @"\A[0-9]+(?:\.[0-9]+){1,4}(?:-[a-zA-Z0-9.]+)?\z") ||
            (p.Kind == "neoforge" && !build.StartsWith(NeoSeries(game), StringComparison.Ordinal)))
            throw new InvalidDataException("Неверная версия загрузчика.");
        var paths = Paths(root, p.Folder);
        var (baseLauncher, vanilla) = await PrepareAsync(root, p.Folder, game, false, "", new PhaseProgress(progress), ct);
        Directory.CreateDirectory(Path.Combine(p.Folder, "mods"));
        string java = baseLauncher.GetJavaPath(vanilla) ?? baseLauncher.GetDefaultJavaPath()!;
        string console = Path.Combine(Path.GetDirectoryName(java)!, "java.exe");
        var neo = p.Kind == "neoforge";
        var id = Token(neo ? "neoforge-" + build : game + "-forge-" + build);
        var url = neo ? NeoMaven + $"{build}/neoforge-{build}-installer.jar" : ForgeMaven + $"{game}-{build}/forge-{game}-{build}-installer.jar";
        var profile = paths.GetVersionJsonPath(id);
        var receipt = Path.Combine(root, "8to1-installers", id + ".ok");
        if (!File.Exists(receipt) || !Complete(profile, paths.Library, game, id))
        {
            progress.Report(("Проверка установщика " + id, 70));
            try { await InstallOfficial(root, console, url, id, game, progress, ct); }
            catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException)
            {
                progress.Report(("Сбой сети. Повтор установки " + id, 74));
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
                await InstallOfficial(root, console, url, id, game, progress, ct);
            }
            if (!Complete(profile, paths.Library, game, id)) throw new InvalidDataException("Не все файлы загрузчика установлены. Повтори проверку.");
        }
        var model = JsonNode.Parse(await File.ReadAllTextAsync(profile, ct))!.AsObject();
        var changed = model["jar"]?.ToString() != game;
        // The classpath uses the base game jar even when version_name is the loader ID.
        if (model["arguments"]?["jvm"] is JsonArray jvm)
        {
            for (int index = 0; index < jvm.Count; index++)
            {
                if (jvm[index] is not JsonValue value || !value.TryGetValue<string>(out var arg)
                    || !arg.StartsWith("-DignoreList=", StringComparison.Ordinal)
                    || !arg.Contains("${version_name}.jar", StringComparison.Ordinal)) continue;
                jvm[index] = arg.Replace("${version_name}.jar", game + ".jar");
                changed = true;
            }
        }
        if (changed)
        {
            model["jar"] = game;
            await StoreAsync(profile, model.ToJsonString(), ct);
        }
        var launcher = new MinecraftLauncher(MinecraftLauncherParameters.CreateDefault(paths, Http));
        var selected = await launcher.GetVersionAsync(id, ct);
        if (selected.ParentVersion?.Id != game || selected.MainJarId != game) throw new InvalidDataException("Неверная базовая версия профиля.");
        await StoreAsync(receipt, id, ct);
        await StoreAsync(Path.Combine(p.Folder, ".8to1-" + p.Kind + "-version.txt"), build, ct);
        await StoreAsync(Stamp(p.Folder, p.Kind), JsonSerializer.Serialize(new Ready(game, id, Path.GetRelativePath(paths.Runtime, java))), ct);
        progress.Report(("Установлено  /  " + id, 100));
        return (launcher, selected);
    }
}
