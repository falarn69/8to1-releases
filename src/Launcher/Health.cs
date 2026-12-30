using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal record Finding(string Message, string? File = null, string? Project = null, bool Error = false);
internal record HealthReport(List<Finding> Issues, Dictionary<string,string> Files)
{
    public string Status => Issues.Any(x => x.Error) ? "Есть ошибки" : Issues.Count > 0 ? "Есть замечания" : "Всё готово";
}

internal static class Health
{
    static readonly Dictionary<string,string> Libraries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fabric-api"]="P7dR8mSH", ["fabric"]="P7dR8mSH", ["cloth-config"]="9s6osm5g",
        ["cloth_config"]="9s6osm5g", ["architectury"]="lhGA9TYQ", ["geckolib"]="8BmcQJ2H",
        ["fabric-language-kotlin"]="Ha28R6CL", ["sodium"]="AANobbMI", ["modmenu"]="mOgUt4GM",
        ["balm"]="MBAkmtvl", ["yet_another_config_lib_v3"]="1eAoo2KR", ["curios"]="vvuO3ImH"
    };

    static void Metadata(ZipArchive zip, Pack p, string file, List<Finding> issues,
        List<(string File,string Id,string Range)> needs, HashSet<string> providers)
    {
        string Read(ZipArchiveEntry entry)
        {
            if(entry.Length > 1024*1024) throw new InvalidDataException();
            using var reader=new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }
        var fabric=zip.GetEntry("fabric.mod.json");
        var forge=zip.GetEntry("META-INF/mods.toml");
        var neo=zip.GetEntry("META-INF/neoforge.mods.toml");
        if(p.Kind=="fabric" && fabric!=null)
        {
            using var json=JsonDocument.Parse(Read(fabric),new JsonDocumentOptions{AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip});
            var root=json.RootElement;
            // Fabric bundles some dependencies as nested JARs. Read only declared metadata.
            if(root.TryGetProperty("jars",out var nested) && nested.ValueKind==JsonValueKind.Array)
            {
                long remaining=32*1024*1024;
                foreach(var jar in nested.EnumerateArray().Take(128))
                {
                    if(!jar.TryGetProperty("file",out var name)||name.GetString() is not {} path||
                        zip.GetEntry(path) is not {} member||member.Length>remaining||member.Length>8*1024*1024)continue;
                    remaining-=member.Length;
                    using var data=member.Open();
                    using var embedded=new ZipArchive(data,ZipArchiveMode.Read);
                    if(embedded.GetEntry("fabric.mod.json") is not {} description)continue;
                    using var details=JsonDocument.Parse(Read(description),new JsonDocumentOptions{AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip});
                    if(details.RootElement.TryGetProperty("id",out var provided)&&provided.GetString() is {} innerId)
                        providers.Add(innerId);
                }
            }
            if(root.TryGetProperty("provides",out var aliases) && aliases.ValueKind==JsonValueKind.Array)
                foreach(var name in aliases.EnumerateArray()) if(name.ValueKind==JsonValueKind.String)providers.Add(name.GetString()!);
            if(root.TryGetProperty("depends",out var deps))
                foreach(var dep in deps.EnumerateObject())
                    needs.Add((file,dep.Name,dep.Value.ToString()));
        }
        else if(p.Kind is "forge" or "neoforge" && (p.Kind=="neoforge"?neo??forge:forge) is {} toml)
        {
            var blocks=Regex.Split(Read(toml),@"(?m)^\s*\[\[");
            foreach(var block in blocks)
            {
                var id=Regex.Match(block,"(?im)^\\s*modId\\s*=\\s*[\"']([a-z0-9_.-]+)[\"']").Groups[1].Value;
                if(id.Length==0)continue;
                if(block.StartsWith("mods]"))providers.Add(id);
                if(!block.StartsWith("dependencies.") ||
                    !Regex.IsMatch(block,"(?im)^\\s*(mandatory\\s*=\\s*true|type\\s*=\\s*[\"']required[\"'])") ||
                    Regex.IsMatch(block,"(?im)^\\s*side\\s*=\\s*[\"']SERVER[\"']"))continue;
                needs.Add((file,id,Regex.Match(block,"(?im)^\\s*versionRange\\s*=\\s*[\"']([^\"']+)").Groups[1].Value));
            }
        }
        else if((p.Kind=="fabric" && (forge??neo)!=null) ||
            (p.Kind is "forge" or "neoforge" && fabric!=null && forge==null && neo==null && zip.GetEntry("mcmod.info")==null) ||
            (p.Kind=="forge" && neo!=null && forge==null))
            issues.Add(new($"{file} · Метаданные другого загрузчика. Проверь вариант для {p.Kind}.",file));
    }

    internal static HealthReport Scan(Pack p, Func<string,Pack,string?> identify,bool deep=false)
    {
        var issues=new List<Finding>();
        var files=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var providers=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"minecraft","java","fabricloader","forge","neoforge"};
        var needs=new List<(string File,string Id,string Range)>();
        var dir=Path.Combine(p.Folder,"mods");
        PackArchive.PlainDirectory(dir);
        if(!Directory.Exists(dir))return new(issues,files);
        var manifest=deep?ContentFiles.Read(p.Folder):[];
        foreach(var path in Directory.EnumerateFiles(dir).OrderByDescending(File.GetLastWriteTimeUtc))
        {
            var info=new FileInfo(path);
            string file=info.Name;
            if(!file.EndsWith(".jar",StringComparison.OrdinalIgnoreCase))continue;
            if(info.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Ссылка в папке модов.");
            files[file]=$"{info.Length}/{info.LastWriteTimeUtc.Ticks}";
            try
            {
                if(deep && manifest.FirstOrDefault(m=>m.path=="mods/"+file && m.Digest.Length==128) is {} known)
                {
                    using var stream=File.OpenRead(path);
                    if(Convert.ToHexStringLower(System.Security.Cryptography.SHA512.HashData(stream))!=known.Digest)
                        issues.Add(new($"{file} · Содержимое отличается от файла Modrinth. Проверь, менял ли ты его.",file));
                }
                using var zip=ZipFile.OpenRead(path);
                int before=issues.Count;
                Metadata(zip,p,file,issues,needs,providers);
                var id=identify(path,p);
                if(id==null)
                {
                    if(issues.Count==before)issues.Add(new($"{file} · Не удалось определить мод для {p.Kind}.",file));
                    continue;
                }
                providers.Add(id);
                if(!ids.TryAdd(id,file))issues.Add(new($"Дубликат {id} · {file} и {ids[id]}. Можно отключить более старый по дате файла.",file,null,true));
            }
            catch(Exception e) when(e is InvalidDataException or IOException or JsonException or InvalidOperationException)
            {
                issues.Add(new($"{file} · Не удалось прочитать архив или описание мода.",file,null,true));
            }
        }
        if(providers.Contains("fabric-api"))providers.Add("fabric");
        foreach(var (file,id,range) in needs.Distinct())
        {
            if(id=="minecraft")
            {
                var exact=Regex.Match(range,p.Kind=="fabric"?@"^=?(\d+\.\d+(?:\.\d+)?)$":@"^\[(\d+\.\d+(?:\.\d+)?)\]$");
                if(exact.Success && exact.Groups[1].Value!=p.Version)
                    issues.Add(new($"{file} · Требуется Minecraft {range}, выбрана {p.Version}.",file,null,true));
                continue;
            }
            if(providers.Contains(id))continue;
            if(id.StartsWith("fabric-") && Regex.IsMatch(id,@"-v\d+$") && !providers.Contains("fabric-api"))
                issues.Add(new($"{file} · Проверь Fabric API. Не найден модуль {id}.",null,"P7dR8mSH"));
            else if(Libraries.TryGetValue(id,out var project))
                issues.Add(new($"{file} · Не найдена библиотека {id} {range}. Она может быть встроена в другой мод.",null,project));
            else if(!id.StartsWith("fabric-")) issues.Add(new($"{file} · Проверь зависимость {id} {range}. Отдельного файла не видно."));
        }
        foreach(var pair in new[]{("optifine","iris"),("optifine","oculus"),("optifine","sodium"),("optifine","embeddium"),("optifine","rubidium"),("rubidium","embeddium"),("sodium","embeddium")})
            if(ids.TryGetValue(pair.Item1,out var path) && ids.ContainsKey(pair.Item2))
                issues.Add(new($"Конфликт рендера · {pair.Item1} и {pair.Item2}.",path,null,true));
        return new(issues,files);
    }

    internal static string Analyze(string text)
    {
        bool Has(string term)=>text.Contains(term,StringComparison.OrdinalIgnoreCase);
        if(Has("OutOfMemoryError")||Has("Java heap space"))return "Не хватило памяти Java. Сравни лимит ОЗУ с доступной памятью.";
        if(Has("Could not reserve enough space"))return "Не удалось выделить память Java. Уменьши лимит ОЗУ.";
        if(Has("UnsupportedClassVersionError")||Has("compiled by a more recent version"))
            return "Для одного из модов нужна другая Java. Проверь файлы игры и версию мода.";
        if(Has("GLFW error 65542")||Has("Failed to create window"))return "Сбой OpenGL. Проверь драйвер видеокарты и поддержку версии игры.";
        if(Has("ShaderCompileException")||Has("Failed to compile shader")||Has("Shader compilation failed"))
            return "Не удалось собрать шейдер. Попробуй запуск без шейдеров.";
        if(Has("Watching Server")||Has("A single server tick took")||Has("ServerHangWatchdog"))return "Мир завис при обработке игрового тика. Проверь последние изменения модов.";
        if(Has("ZipException")||Has("zip END header not found"))return "Ошибка чтения архива. Проверь целостность модов и файлов игры.";
        if(Has("Missing mandatory dependencies")||Has("requires version")||Has("MissingModsException"))return "Загрузчик сообщает о недостающей или неподходящей зависимости.";
        if(Has("Incompatible mods found")||Has("ModResolutionException")||Has("DuplicateModsFoundException"))return "Загрузчик обнаружил несовместимость модов. Проверь версии и дубликаты.";
        if(Has("MixinApplyError")||Has("ModLoadingException")||Has("MixinTransformerError"))return "Вероятен конфликт модов при загрузке. Сравни состав с последним успешным запуском.";
        return "Точная причина неизвестна. Проверь последние изменения и журнал игры.";
    }

    internal static string Crash(Pack p,DateTime since)
    {
        var files=new List<FileInfo>();
        foreach(string name in new[]{"crash-reports","logs"})
        {
            var dir=Path.Combine(p.Folder,name);
            if(!Directory.Exists(dir))continue;
            PackArchive.PlainDirectory(dir);
            var newest=new DirectoryInfo(dir).EnumerateFiles(name=="logs"?"latest.log":"crash-*.txt")
                .Where(f=>f.LastWriteTimeUtc>=since && !f.Attributes.HasFlag(FileAttributes.ReparsePoint))
                .MaxBy(f=>f.LastWriteTimeUtc);
            if(newest!=null)files.Add(newest);
        }
        if(files.Count==0)return "Свежего журнала нет. Проверь файлы игры и моды.";
        string answer="";
        foreach(var file in files)
        {
            using var input=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(file.Name=="latest.log")input.Position=Math.Max(0,input.Length-262144);
            var bytes=new byte[262144];
            var text=System.Text.Encoding.UTF8.GetString(bytes,0,input.ReadAtLeast(bytes,bytes.Length,false));
            var hint=Analyze(text);
            var suspect=Regex.Match(text,@"(?im)^\s*(?:Failure message: Mod |Mod ID:\s*|Mod File:\s*|[- ]*Mod ')([\w .+-]{2,75})");
            answer=hint+"\n"+file.Name+(suspect.Success?"   /   В отчёте упомянут "+suspect.Groups[1].Value:"");
            if(!hint.StartsWith("Точная"))break;
        }
        return answer;
    }
}