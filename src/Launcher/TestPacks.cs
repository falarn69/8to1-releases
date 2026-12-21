#if INSPECT
using System.IO;
using System.IO.Compression;
using System.Text.Json;
namespace LauncherLab;
public partial class MainWindow
{
    async Task TestPacks(Pack p,Action<string> log)
    {
        var path=Path.Combine(cfg.Folder,"test.mrpack");
        var sample=Path.Combine(AppContext.BaseDirectory,"sample.mrpack");
        if(File.Exists(sample)){
            var imported=await PackArchive.Import(sample,cfg.Folder,new Progress<(string Text,double Percent)>(),default);
            log($"Sample {imported.Pack.Name} / {imported.Pack.Version} / {imported.Pack.LoaderVersion} / {imported.Count} files");
        }
        var progress=new Progress<(string Text,double Percent)>();
        await PackArchive.Export(p with{LoaderVersion="0.16.14"},path,default);
        using(var archive=ZipFile.Open(path,ZipArchiveMode.Update)){
            if(archive.Entries.Count!=1)throw new Exception("extra files");
            using(var text=new StreamWriter(archive.CreateEntry("overrides/config/sample.json").Open()))text.Write("{}");
            using(var text=new StreamWriter(archive.CreateEntry("client-overrides/config/sample.json").Open()))text.Write("{\"client\":true}");
        }
        var result=await PackArchive.Import(path,cfg.Folder,progress,default);
        if(!result.Pack.Fabric||result.Count!=2||!result.Projects.Contains("P7dR8mSH")||
           !File.ReadAllText(Path.Combine(result.Pack.Folder,"config","sample.json")).Contains("client"))throw new Exception("Import failed");
        log("MRPACK roundtrip OK");
        using(var archive=ZipFile.Open(path,ZipArchiveMode.Update))
            archive.CreateEntry("overrides/config/../../escape.txt");
        try{await PackArchive.Import(path,cfg.Folder,progress,default);throw new Exception("Invalid archive accepted");}
        catch(InvalidDataException){log("Path traversal rejected");}
        var mod=Directory.GetFiles(Path.Combine(result.Pack.Folder,"mods"),"*.jar").Single();
        using var versions=JsonDocument.Parse(await http.GetStringAsync("https://api.modrinth.com/v2/project/P7dR8mSH/version?loaders=%5B%22fabric%22%5D&game_versions=%5B%221.21.1%22%5D"));
        var old=versions.RootElement.EnumerateArray().Where(v=>v.GetProperty("version_type").ToString()=="release").OrderByDescending(v=>v.GetProperty("date_published").GetDateTime()).Skip(1).First().GetProperty("files")[0];
        var asset=new ContentFile(old.GetProperty("filename").ToString(),new(){{"sha512",old.GetProperty("hashes").GetProperty("sha512").ToString()}},[old.GetProperty("url").ToString()],old.GetProperty("size").GetInt64());
        File.Move(mod,mod+".test");
        using(var output=File.Create(Path.Combine(result.Pack.Folder,"mods",Path.GetFileName(asset.path))))await ContentFiles.Fetch(asset,output,_=>{},default);
        var report=await ModInstaller.Apply(result.Pack,["P7dR8mSH"],new Progress<string>(),new(),default);
        if(!File.Exists(mod)||!report.Contains(": 1")||Directory.GetFiles(Path.Combine(result.Pack.Folder,".8to1-history"),"*.jar",SearchOption.AllDirectories).Length!=1)throw new Exception("Update failed: "+report);
        log("Mod replacement and backup OK");
        foreach(var kind in new[]{"forge","neoforge"}){
            var dir=Path.Combine(cfg.Folder,kind);
            Directory.CreateDirectory(dir);
            var file=await ModInstaller.InstallAsync("u6dRKJwZ","mod","1.21.1",kind,dir,new Progress<string>(),default);
            log(kind+" "+file);
        }
        foreach(var (loader,game,project) in new[]{("forge","26.4.1","MBAkmtvl"),("neoforge","26.4.1","LOpKHB2A"),("forge","1.20.1","LOpKHB2A"),("fabric","1.21.1","LOpKHB2A")}){
            var dir=Path.Combine(cfg.Folder,"test-"+loader+game);
            var choices=await ModInstaller.Choices(project,game,loader,default);
            var tracked=new List<string>();
            var jar=await ModInstaller.InstallAsync(project,"mod",game,loader,dir,new Progress<string>(),default,tracked,choices.First().Id);
            if(jar!=choices.First().Filename || !tracked.Contains(project) || project=="LOpKHB2A"&&!tracked.Contains("MBAkmtvl"))
                throw new Exception("Dependency mismatch "+jar);
            var again=await ModInstaller.InstallAsync(project,"mod",game,loader,dir,new Progress<string>(),default,null,choices.First().Id);
            if(jar!=again || Directory.GetFiles(Path.Combine(dir,"mods"),"*.jar").Length!=tracked.Count)throw new Exception("Duplicate install");
            log($"{loader} {game} {jar} / {tracked.Count} mods OK");
            if(loader=="forge" && game=="26.4.1")
            {
                var disabledTestPath=Path.Combine(dir,"mods",jar);
                File.Move(disabledTestPath,disabledTestPath+".disabled");
                try
                {
                    await ModInstaller.InstallAsync(project,"mod",game,loader,dir,new Progress<string>(),default);
                    throw new Exception("Disabled mod was silently installed");
                }
                catch(InvalidDataException ex) when(ex.Message.Contains("отключённая")){log("Disabled mod protected");}
                if(File.Exists(disabledTestPath)||!File.Exists(disabledTestPath+".disabled"))throw new Exception("Disabled files changed");
                var neo=(await ModInstaller.Choices(project,game,"neoforge",default)).First();
                if(!choices.Any(v=>v.Id==neo.Id))
                {
                    try
                    {
                        await ModInstaller.InstallAsync(project,"mod",game,loader,dir,new Progress<string>(),default,null,neo.Id);
                        throw new Exception("Wrong platform accepted");
                    }
                    catch(InvalidDataException ex) when(ex.Message.Contains("совместимой")){log("Wrong platform rejected");}
                }
            }
        }
    }
}
#endif
