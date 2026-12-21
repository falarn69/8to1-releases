using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal static partial class GameEngine
{
    // Older distribution profiles carry the universal JAR inside the installer.
    static async Task InstallLegacy(ZipArchive installer,JsonElement profile,string root,string game,string id,CancellationToken ct)
    {
        var install=profile.GetProperty("install");
        if(install.GetProperty("minecraft").GetString()!=game)throw new InvalidDataException("Установщик другой версии Forge.");
        var main=install.GetProperty("path").GetString();
        var embedded=installer.GetEntry(install.GetProperty("filePath").GetString()!)??throw new InvalidDataException("В архиве отсутствует Forge.");
        var model=JsonNode.Parse(profile.GetProperty("versionInfo").GetRawText())!.AsObject();
        model["id"]=id;model["jar"]=game;model["inheritsFrom"]=game;
        var libs=model["libraries"]!.AsArray().OfType<JsonObject>().Where(lib=>lib["clientreq"]?.ToString()!="false" &&
            (lib["name"]?.ToString()==main || lib["natives"]==null)).ToArray();
        if(!libs.Any(x=>x["name"]?.ToString()==main))throw new InvalidDataException("Отсутствует библиотека Forge.");
        var normalized=new JsonArray();
        foreach(var lib in libs)
        {
            ct.ThrowIfCancellationRequested();
            string name=lib["name"]!.ToString();
            var parts=name.Split(':');
            if(parts.Length!=3||parts.Any(x=>!Regex.IsMatch(x,@"\A[\w-][\w.+-]*\z")||x.Contains("..")))
                throw new InvalidDataException("Неизвестный формат библиотеки "+name);
            string relative=parts[0].Replace('.','/')+"/"+parts[1]+"/"+parts[2]+"/"+parts[1]+"-"+parts[2]+".jar";
            var dest=PackArchive.Safe(Path.Combine(root,"libraries"),relative);
            PackArchive.PlainDirectory(Path.GetDirectoryName(dest)!);
            if(new FileInfo(dest).LinkTarget!=null)throw new IOException("Ссылка вместо библиотеки.");
            var checks=lib["checksums"]?.AsArray().Select(x=>x!.ToString()).ToArray()??[];
            byte[] data;
            if(name==main)
            {
                using var buffer=new MemoryStream();
                using var input=embedded.Open();
                await input.CopyToAsync(buffer,ct);
                data=buffer.ToArray();
            }
            else
            {
                data=await LegacyLibrary(relative,checks,lib["url"]!=null,ct);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            var sha=Convert.ToHexStringLower(SHA1.HashData(data));
            if(!File.Exists(dest)||new FileInfo(dest).Length!=data.Length||!SHA256.HashData(await File.ReadAllBytesAsync(dest,ct)).SequenceEqual(SHA256.HashData(data)))
            {
                var stage=dest+"."+Guid.NewGuid().ToString("N")+".part";
                try{await File.WriteAllBytesAsync(stage,data,ct);File.Move(stage,dest,true);}
                finally{File.Delete(stage);}
            }
            normalized.Add(new JsonObject{["name"]=name,["downloads"]=new JsonObject{["artifact"]=new JsonObject{
                ["path"]=relative,["sha1"]=sha,["size"]=data.Length,["url"]=""}}});
        }
        model["libraries"]=normalized;
        await StoreAsync(Path.Combine(root,"versions",id,id+".json"),model.ToJsonString(),ct);
    }

    static async Task<byte[]> LegacyLibrary(string path,string[] hashes,bool forge,CancellationToken ct)
    {
        const string mojang="https://libraries.minecraft.net/",maven="https://maven.minecraftforge.net/";
        foreach(var source in forge?new[]{maven,mojang}:new[]{mojang,maven})
        {
            try
            {
                var url=source+path;
                var data=await Http.GetByteArrayAsync(url,ct);
                if(hashes.Length>0)
                {
                    if(!hashes.Contains(Convert.ToHexString(SHA1.HashData(data)),StringComparer.OrdinalIgnoreCase))continue;
                }
                else
                {
                    var hash=(await Http.GetStringAsync(url+".sha1",ct)).Trim().Split(' ')[0];
                    if(!string.Equals(hash,Convert.ToHexString(SHA1.HashData(data)),StringComparison.OrdinalIgnoreCase))continue;
                }
                return data;
            }
            catch(HttpRequestException ex)when(ex.StatusCode==System.Net.HttpStatusCode.NotFound){}
        }
        throw new InvalidDataException("Не найдена проверенная библиотека "+path);
    }
}
