using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Version;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal static partial class GameEngine
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly HttpClient Http = CreateClient();
    private static readonly Dictionary<string, string> FabricProfiles = new();

    // Validate before replacing a library. Cancellation leaves the previous file intact.
    private sealed class VerifiedInstaller(HttpClient client) : GameInstallerBase(client)
    {
        protected override async ValueTask Install(IEnumerable<GameFile> source, CancellationToken ct)
        {
            var files = source.Where(f => !string.IsNullOrEmpty(f.Path) && !string.IsNullOrEmpty(f.Url)).ToArray();
            int done = 0;
            var workers = new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = ct };
            await Parallel.ForEachAsync(files, workers, async (file, token) =>
            {
                await TransferMeter.Wait(token);
                if (NeedUpdate(file))
                {
                    var staged = file with
                    {
                        Path = file.Path + "." + Guid.NewGuid().ToString("N") + ".part"
                    };
                    try
                    {
                        for (var attempt = 0; ; attempt++)
                        {
                            try
                            {
                                await Download(staged, null, token);
                                TransferMeter.Add(new FileInfo(staged.Path!).Length);
                                await TransferMeter.Wait(token);
                                break;
                            }
                            catch (Exception ex) when (attempt < 2 && !token.IsCancellationRequested &&
                                (ex is TaskCanceledException || ex is HttpRequestException http &&
                                    (http.StatusCode == null || (int)http.StatusCode is 408 or 429 or >= 500)))
                            {
                                File.Delete(staged.Path!);
                                await Task.Delay(TimeSpan.FromSeconds(1 << attempt), token);
                            }
                        }
                        token.ThrowIfCancellationRequested();
                        if (NeedUpdate(staged))
                            throw new InvalidDataException("Проверка файла не пройдена: " + file.Name);
                        File.Move(staged.Path!, file.Path!, true);
                    }
                    finally
                    {
                        if (File.Exists(staged.Path))
                            File.Delete(staged.Path);
                    }
                }
                await file.ExecuteUpdateTask(token);
                FireFileProgress(files.Length, Interlocked.Increment(ref done), file.Name, InstallerEventType.Done);
            });
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new SocketsHttpHandler
        {
            MaxConnectionsPerServer = 8,
            PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        })
        {
            Timeout = TimeSpan.FromMinutes(3)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("8to1-Launcher/0.12.2");
        return client;
    }
    private static string Token(string value)
    {
        if (value.Length > 90 || !Regex.IsMatch(value, @"\A[a-zA-Z0-9][a-zA-Z0-9._ +\-]*\z") ||
            value.EndsWith('.') || value.EndsWith(' ') || value.Contains(".."))
            throw new ArgumentException("Выберите версию из каталога.");
        return value;
    }
    private static MinecraftPath Paths(string root, string gameDir)
    {
        root = Path.GetFullPath(root);
        return new MinecraftPath(Path.GetFullPath(gameDir), root)
        {
            Versions = Path.Combine(root, "versions"),
            Library = Path.Combine(root, "libraries"),
            Runtime = Path.Combine(root, "runtime")
        };
    }
    private static string Stamp(string gameDir, string loader) =>
        Path.Combine(gameDir, ".8to1-" + loader + ".json");
    private record Ready(string Version, string Id, string Java);
    public static bool IsInstalled(string root, string gameDir, string version, string loader)
    {
        try
        {
            var path = Paths(root, gameDir);
            var file = Stamp(path.BasePath, loader);
            if (!File.Exists(file))
                return false;
            var stamp = JsonSerializer.Deserialize<Ready>(File.ReadAllText(file));
            return stamp != null && stamp.Version == version &&
                (loader != "vanilla" || stamp.Id == version) &&
                (loader != "fabric" || (stamp.Id.StartsWith("fabric-loader-", StringComparison.Ordinal) &&
                    stamp.Id.EndsWith("-" + version, StringComparison.Ordinal) && !IsHistorical(version))) &&
                File.Exists(path.GetVersionJarPath(Token(version))) &&
                File.Exists(path.GetVersionJsonPath(Token(stamp.Id))) &&
                File.Exists(Path.Combine(path.Runtime, stamp.Java));
        }
        catch { return false; }
    }
    private static async Task StoreAsync(string file, string contents, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            await File.WriteAllTextAsync(temporary, contents, ct);
            File.Move(temporary, file, true);
        }
        finally { File.Delete(temporary); }
    }

    private static async Task<string> FabricAsync(MinecraftPath path, string version, string requested, CancellationToken ct)
    {
        var pin = Path.Combine(path.BasePath, ".8to1-loader-" + version + ".txt");
        string loader;
        string meta = "https://meta.fabricmc.net/v2/versions/loader/" + Uri.EscapeDataString(version);
        if (!string.IsNullOrEmpty(requested))
            loader = Token(requested);
        else if (File.Exists(pin))
            loader = Token((await File.ReadAllTextAsync(pin, ct)).Trim());
        else
        {
            var list = await Http.GetFromJsonAsync<JsonElement>(meta, ct);
            var chosen = list.EnumerateArray().Select(x => x.GetProperty("loader"))
                .FirstOrDefault(x => x.GetProperty("stable").GetBoolean());
            if (chosen.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("Для этой версии нет стабильного Fabric Loader.");
            loader = Token(chosen.GetProperty("version").GetString()!);
        }
        var id = Token("fabric-loader-" + loader + "-" + version);
        var file = path.GetVersionJsonPath(id);
        if (!FabricProfiles.TryGetValue(id, out var json))
        {
            var source = await Http.GetStringAsync(meta + "/" + Uri.EscapeDataString(loader) + "/profile/json", ct);
            var doc = JsonNode.Parse(source)?.AsObject();
            if (doc?["id"]?.GetValue<string>() != id || doc["inheritsFrom"]?.GetValue<string>() != version)
                throw new InvalidDataException("Профиль Fabric не соответствует версии.");
            // JsonVersion uses its own ID for the classpath when no "jar" is declared.
            doc["jar"] = version;
            json = doc.ToJsonString();
            FabricProfiles.Add(id, json);
        }
        if (!File.Exists(file) || await File.ReadAllTextAsync(file, ct) != json)
            await StoreAsync(file, json, ct);
        if (!File.Exists(pin))
            await StoreAsync(pin, loader, ct);
        return id;
    }

    public static async Task InstallAsync(string root, Pack pack,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await Task.Run(() => PreparePack(root, pack, progress, ct), ct).ConfigureAwait(false);
        }
        finally { Gate.Release(); }
    }

    // The profile stores a short memory specification, never a raw Java command line.
    internal static (int Minimum, int Maximum) Memory(string? text)
    {
        int minimum = 0, maximum = Environment.Is64BitOperatingSystem ? 2048 : 1024;
        int limit = Environment.Is64BitOperatingSystem ? 65536 : 1024;
        bool seenMin = false, seenMax = false;
        foreach (var arg in (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Regex.Match(arg, @"\A-Xm([sx])([1-9][0-9]{0,4})([MmGg])\z");
            if (!m.Success)
                throw new ArgumentException("Для памяти Java укажи, например, -Xms512M -Xmx4G или оставь поле пустым.");
            int amount = int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            if (m.Groups[3].Value is "G" or "g")
                amount *= 1024;
            if (amount < 256 || amount > limit)
                throw new ArgumentException($"Память Java должна быть от 256 до {limit} МБ.");
            switch (m.Groups[1].Value)
            {
                case "s" when !seenMin:
                    minimum = amount;
                    seenMin = true;
                    break;
                case "x" when !seenMax:
                    maximum = amount;
                    seenMax = true;
                    break;
                default:
                    throw new ArgumentException("Укажи каждый параметр памяти только один раз.");
            }
        }
        if (minimum > maximum)
            throw new ArgumentException("Начальная память -Xms не должна превышать максимум -Xmx.");
        return (minimum, maximum);
    }

    public static Task<Process> LaunchAsync(
        string root, Pack pack, MinecraftSession session,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct, Invite? invite=null)
    {
        if (session is not { IsValid: true } || string.IsNullOrWhiteSpace(session.Username)
            || !Guid.TryParseExact(session.Uuid, "N", out var uuid) || uuid == Guid.Empty
            || !Guid.TryParse(session.ClientId, out var client) || client == Guid.Empty
            || string.IsNullOrWhiteSpace(session.AccessToken))
            throw new InvalidOperationException("Для запуска войди в Microsoft с лицензией Java Edition.");

        return StartAsync(root, pack, () => new MSession
        {
            Username = session.Username,
            UUID = session.Uuid,
            Xuid = session.Xuid,
            UserType = "msa",
            AccessToken = session.AccessToken
        }, session.ClientId, () =>
        {
            if (!session.IsValid)
                throw new InvalidOperationException("Сеанс Microsoft завершён. Войди снова.");
        }, progress, ct,invite);
    }

    /// <summary>Ник для офлайн-режима: 3–16 символов, латиница, цифры и «_».</summary>
    public static bool IsValidNickname(string? nick) =>
        nick is { Length: >= 3 and <= 16 } && nick.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');

    /// <summary>Тот же UUID, который вычисляет сам Minecraft для офлайн-игрока: у одного ника всегда один мир и инвентарь.</summary>
    public static string OfflineUuid(string nick)
    {
        var hash = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes("OfflinePlayer:" + nick));
        hash[6] = (byte)((hash[6] & 0x0f) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3f) | 0x80);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Запуск без входа в Microsoft: только локальный ник. На серверах с online-mode такая игра не пустит.</summary>
    public static Task<Process> LaunchOfflineAsync(
        string root, Pack pack, string nickname,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct, Invite? invite=null)
    {
        nickname = nickname.Trim();
        if (!IsValidNickname(nickname))
            throw new InvalidOperationException("Ник для игры: от 3 до 16 символов, только латинские буквы, цифры и «_».");
        return StartAsync(root, pack, () => new MSession
        {
            Username = nickname,
            UUID = OfflineUuid(nickname),
            Xuid = "",
            UserType = "Mojang",
            AccessToken = "0"
        }, null, () => { }, progress, ct,invite);
    }

    private static async Task<Process> StartAsync(
        string root, Pack pack, Func<MSession> makeSession, string? clientId, Action verify,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct, Invite? invite=null)
    {
        var (min, max) = Memory(pack.Args);
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(async () =>
            {
                var (launcher, selected) = await PreparePack(root, pack, progress, ct);
                ct.ThrowIfCancellationRequested();
                progress.Report(("Запуск Minecraft", 100));
                var options = new MLaunchOption
                {
                    Session = makeSession(),
                    GameLauncherName = "8to1",
                    GameLauncherVersion = "0.12.2",
                    MinimumRamMb = min,
                    MaximumRamMb = max
                };
                if (clientId != null)
                    options.ClientId = clientId;
                if(invite!=null){options.ServerIp=invite.Host;options.ServerPort=invite.Port;}
                var process = launcher.BuildProcess(selected, options);
                try
                {
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.CreateNoWindow = true;
                    process.StartInfo.RedirectStandardOutput = false;
                    process.StartInfo.RedirectStandardError = false;
                    ct.ThrowIfCancellationRequested();
                    verify();
                    WorldBridge.Prepare(process.StartInfo,pack);
                    if (!process.Start())
                        throw new InvalidOperationException("Не удалось запустить Java.");
                    return process;
                }
                catch
                {
                    process.Dispose();
                    throw;
                }
                finally
                {
                    // The client needs the token at startup only. Do not retain it in launch metadata.
                    process.StartInfo.Arguments = string.Empty;
                }
            }, ct).ConfigureAwait(false);
        }
        finally { Gate.Release(); }
    }

    private static async Task<(MinecraftLauncher Launcher, IVersion Version)> PrepareAsync(
        string root, string gameDir, string version, bool fabric, string requested,
        IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        Token(version);
        var paths = Paths(root, gameDir);
        paths.CreateDirs();
        if (fabric) Directory.CreateDirectory(Path.Combine(paths.BasePath, "mods"));
        progress.Report(("Проверка версии и загрузчика", 1));
        string id = fabric ? await FabricAsync(paths, version, requested, ct) : version;
        var parameters = MinecraftLauncherParameters.CreateDefault(paths, Http);
        parameters.GameInstaller = new VerifiedInstaller(Http) { CheckFileChecksum = true, CheckFileSize = true };
        var launcher = new MinecraftLauncher(parameters);
        var selected = await launcher.GetVersionAsync(id, ct);
        var vanilla = fabric ? selected.ParentVersion : selected;
        if (vanilla == null || vanilla.Id != version || vanilla.Client == null)
            throw new InvalidDataException("Не найден манифест клиента Minecraft.");
        progress.Report(("Список библиотек, ресурсов и Java", 4));
        var all = (await launcher.ExtractFiles(vanilla, ct)).ToList();
        if (fabric)
        {
            // CmlLib defaults the main JAR to the profile ID. A Fabric profile has
            // no client JAR of its own and inherits the vanilla JAR and runtime.
            if (selected.MainJarId != version)
                throw new InvalidDataException("Профиль Fabric ссылается на другую версию игры.");
            var extractor = launcher.FileExtractors.OfType<LibraryFileExtractor>().Single();
            foreach (var library in await extractor.Extract(paths, selected, launcher.RulesContext, ct))
            {
                if (!Uri.TryCreate(library.Url, UriKind.Absolute, out var uri) ||
                    uri.Scheme != "https" || uri.Host != "maven.fabricmc.net")
                    throw new InvalidDataException("Неизвестный источник библиотеки Fabric.");
                if (!string.IsNullOrEmpty(library.Hash))
                {
                    all.Add(library);
                    continue;
                }
                var hash = (await Http.GetStringAsync(library.Url + ".sha1", ct)).Trim().ToLowerInvariant();
                if (!Regex.IsMatch(hash, @"\A[0-9a-f]{40}\z"))
                    throw new InvalidDataException("Не удалось проверить библиотеку Fabric.");
                all.Add(library with
                {
                    Hash = hash
                });
            }
        }
        var files = all.Distinct(GameFilePathComparer.Default).ToList();
        double total = files.Sum(x => (double)x.Size);
        progress.Report(($"Подготовлено файлов: {files.Count} · {total / 1e6:0} МБ", 6));
        long last = 0;
        var fileProgress = new SyncProgress<InstallerProgressChangedEventArgs>(p =>
        {
            long now = Environment.TickCount64;
            long prior = Interlocked.Read(ref last);
            if (now - prior < 160 || Interlocked.CompareExchange(ref last, now, prior) != prior)
                return;
            double percent = 6d + 92d * p.ProgressedTasks / Math.Max(1, p.TotalTasks);
            progress.Report(($"Файлы игры · {p.ProgressedTasks} из {p.TotalTasks}", Math.Min(percent, 98)));
        });
        await launcher.GameInstaller.Install(files, fileProgress, null, ct);
        ct.ThrowIfCancellationRequested();
        string? java = launcher.GetJavaPath(selected) ?? launcher.GetDefaultJavaPath();
        if (java == null || !File.Exists(java) || !File.Exists(paths.GetVersionJarPath(version)))
            throw new InvalidDataException("Не удалось установить Java или клиент игры.");
        await StoreAsync(Stamp(paths.BasePath, fabric ? "fabric" : "vanilla"), JsonSerializer.Serialize(new Ready(version, id, Path.GetRelativePath(paths.Runtime, java))), ct);
        progress.Report(("Установка завершена", 100));
        return (launcher, selected);
    }
}

