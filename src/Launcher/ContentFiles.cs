using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace LauncherLab;

internal record ContentFile(string path, Dictionary<string, string> hashes, string[] downloads, long fileSize,
    Dictionary<string, string>? env = null)
{
    internal string Digest => hashes?.GetValueOrDefault("sha512")?.ToLowerInvariant() ?? "";
    internal string Source => downloads?.FirstOrDefault(ContentFiles.Allowed) ?? "";
    internal string Project => Source == "" ? "" : new Uri(Source).Segments[2].TrimEnd('/');
}

internal static class ContentFiles
{
    internal const long Max = 512L * 1024 * 1024;
    internal static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(60),
        DefaultRequestHeaders = { { "User-Agent", "8to1-Launcher/0.12.8" } }
    };
    internal static bool Allowed(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" &&
        u.Host == "cdn.modrinth.com" && u.IsDefaultPort && u.UserInfo.Length == 0 &&
        Regex.IsMatch(u.AbsolutePath, @"\A/data/[a-zA-Z0-9_-]+/versions/[a-zA-Z0-9_-](?:[a-zA-Z0-9_.+-]|%2[bB])*/[^/]+\z");
    internal static async Task FetchResumable(ContentFile item,string dest,string cache,Action<int> progress,CancellationToken ct)
    {
        if(item.fileSize is <1 or >Max || !Regex.IsMatch(item.Digest,@"\A[a-f0-9]{128}\z"))throw new InvalidDataException("Проверь данные файла.");
        PackArchive.PlainDirectory(cache);
        Directory.CreateDirectory(cache);
        var partial=Path.Combine(cache,item.Digest+".resume");
        if(new FileInfo(partial).LinkTarget!=null)throw new IOException("Ссылка в кэше.");
        using var output=new FileStream(dest,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,81920,true);
        try
        {
            if(File.Exists(partial) && new FileInfo(partial).Length is >0 && new FileInfo(partial).Length<item.fileSize)
            {
                using var input=File.OpenRead(partial);
                await input.CopyToAsync(output,ct);
            }
            await Fetch(item,output,progress,ct);
            File.Delete(partial);
        }
        catch(Exception ex) when(ex is IOException or OperationCanceledException or HttpRequestException)
        {
            long length=output.Length;
            output.Close();
            if(length>0 && length<item.fileSize && (!File.Exists(partial)||length>new FileInfo(partial).Length))
            {
                try{File.Move(dest,partial,true);}catch(IOException){}
            }
            throw;
        }
        catch(InvalidDataException){File.Delete(partial);throw;}
    }

    internal static async Task Fetch(ContentFile item, FileStream dest, Action<int> progress, CancellationToken ct)
    {
        if (item.fileSize is < 1 or > Max || item.Source.Length == 0 || !Regex.IsMatch(item.Digest, @"\A[0-9a-f]{128}\z"))
            throw new InvalidDataException("Нужен файл из CDN Modrinth с размером и SHA-512. Файл " + item.path);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
        var buffer = new byte[81920];
        if(dest.Position>0)
        {
            dest.Position=0;
            int n;
            while((n=await dest.ReadAsync(buffer,ct))>0)sha.AppendData(buffer,0,n);
            progress((int)(dest.Position*100/item.fileSize));
        }
        int last = -5;
        for (int attempt = 0; ; attempt++)
        {
            await TransferMeter.Wait(ct);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(5));
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, item.Source);
                if (dest.Position > 0) req.Headers.Range = new RangeHeaderValue(dest.Position, null);
                using var response = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                response.EnsureSuccessStatusCode();
                if (response.StatusCode == HttpStatusCode.PartialContent)
                {
                    if (response.Content.Headers.ContentRange?.From != dest.Position) throw new InvalidDataException("Сервер вернул неверную часть файла.");
                }
                else if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException("Неожиданный ответ CDN.");
                else if (dest.Position != 0) { dest.SetLength(0); dest.Position = 0; sha.GetHashAndReset(); last = -5; }
                using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                int n;
                while ((n = await stream.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    if (dest.Position + n > item.fileSize) throw new InvalidDataException("Размер файла превышает ожидаемый.");
                    await dest.WriteAsync(buffer.AsMemory(0, n), ct);
                    TransferMeter.Add(n);
                    sha.AppendData(buffer, 0, n);
                    await TransferMeter.Wait(ct);
                    int pc = (int)(dest.Position * 100 / item.fileSize);
                    if (pc >= last + 5 || pc == 100) { progress(pc); last = pc; }
                }
                if (dest.Position < item.fileSize) throw new EndOfStreamException();
                break;
            }
            catch (Exception e) when (attempt < 2 && !ct.IsCancellationRequested && dest.Position < item.fileSize &&
                 (e is IOException or OperationCanceledException || e is HttpRequestException h && (h.StatusCode == null || (int)h.StatusCode >= 500)))
            {
                await Task.Delay(1000 * (attempt + 1), ct);
            }
        }
        if (dest.Length != item.fileSize || Convert.ToHexStringLower(sha.GetHashAndReset()) != item.Digest)
            throw new InvalidDataException("Файл не прошёл проверку SHA-512. " + item.path);
    }
    const string Manifest = ".8to1-content.json";
    internal static List<ContentFile> Read(string root)
    {
        var path = Path.Combine(root, Manifest);
        if (!File.Exists(path)) return [];
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint) || new FileInfo(path).Length > 16 * 1024 * 1024)
            throw new InvalidDataException("Недоступен список файлов сборки.");
        return JsonSerializer.Deserialize<List<ContentFile>>(File.ReadAllText(path)) ?? [];
    }
    internal static void Record(string root, IEnumerable<ContentFile> updates, IEnumerable<string>? remove = null)
    {
        var files = Read(root).ToDictionary(f => f.path, StringComparer.OrdinalIgnoreCase);
        foreach (var key in remove ?? []) files.Remove(key);
        foreach (var f in updates) files[f.path] = f;
        var path = Path.Combine(root, Manifest);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try { File.WriteAllText(temp, JsonSerializer.Serialize(files.Values)); File.Move(temp, path, true); }
        finally { File.Delete(temp); }
    }
}
