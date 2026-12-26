using System.Diagnostics;
using System.IO;
using System.Text;
namespace LauncherLab;

internal static class WorldBridge
{
    const string Key="EIGHTTOONE_INVITE";
    internal static bool Fabric(Pack p)=>p.Kind=="fabric"&&p.Version=="26.4.1";
    internal static bool Active(Process? game)=>game!=null&&!game.HasExited&&game.StartInfo.Environment.ContainsKey(Key);
    internal static string? Module(string version,string loader){
        if(loader=="neoforge"&&MainWindow.SteamNeo(version))return "LanNeo";
        if(loader=="fabric")return "LanFabric";
        if(loader!="forge"||!Version.TryParse(version,out var v)||v<new Version(1,6,1))return null;
        if(version=="1.12.2")return "InviteBridge";
        return v<new Version(1,8)?"LanForge7":v<new Version(1,13)?"LanForge8":"LanForge";
    }
    internal static bool Supports(Pack p)=>Module(p.Version,p.Kind)!=null;
    internal static bool Install(Pack p,bool required){
        string? module=Module(p.Version,p.Kind);
        if(module==null)return false;
        string folder=Path.Combine(p.Folder,"mods");
        if(!Directory.Exists(folder)&&!required)return false;
        var dir=Directory.CreateDirectory(folder);
        if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Проверь папку mods.");
        bool legacy=module=="InviteBridge";
        bool steamLegacy=legacy&&Directory.EnumerateFiles(folder,"multiplayer-*.jar").Any();
        if(steamLegacy)module="LanForge8";
        if(legacy&&!steamLegacy&&!Directory.EnumerateFiles(folder,"lanserverproperties*.jar").Any())return false;
        string oldFabric=Path.Combine(folder,"8to1-invite-fabric-26.4.1.jar");
        bool old=Fabric(p)&&(File.Exists(oldFabric)||File.Exists(oldFabric+".disabled"));
        if(old)module="InviteFabric";
        var file=old?oldFabric:Path.Combine(folder,legacy?"8to1-invite-1.0.jar":"8to1-invite-"+module.ToLowerInvariant()+"-2.0.jar");
        if(!required&&!legacy&&!File.Exists(file))return false;
        if(File.Exists(file+".disabled")){
            if(required)throw new IOException("Включи 8to1 Invite в модах сборки и повтори запуск.");
            return false;
        }
        if(Directory.EnumerateFiles(folder,"8to1-invite-*.jar").Any(path=>!string.Equals(file,path,StringComparison.OrdinalIgnoreCase)))
            throw new IOException("В сборке другой 8to1 Invite. Отключи его перед подготовкой.");
        using var jar=typeof(WorldBridge).Assembly.GetManifestResourceStream(module+".jar")??throw new IOException("Нет модуля приглашений для этой сборки.");
        using var mem=new MemoryStream();jar.CopyTo(mem);
        if(File.Exists(file)){
            var info=new FileInfo(file);
            if(info.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Проверь ссылку на файл мода.");
            if(info.Length==mem.Length&&File.ReadAllBytes(file).SequenceEqual(mem.ToArray()))return true;
            if(legacy){
                using var previous=typeof(WorldBridge).Assembly.GetManifestResourceStream(steamLegacy?"InviteBridge.jar":"LanForge8.jar")!;
                using var bytes=new MemoryStream();previous.CopyTo(bytes);
                if(info.Length==bytes.Length&&File.ReadAllBytes(file).SequenceEqual(bytes.ToArray())){
                    var next=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{File.WriteAllBytes(next,mem.ToArray());File.Move(next,file,true);}
                    finally{if(File.Exists(next))File.Delete(next);}
                    return true;
                }
            }
                throw new IOException("В папке mods уже есть другой файл 8to1 Invite. Он сохранён без изменений.");
        }else{
            var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{File.WriteAllBytes(tmp,mem.ToArray());File.Move(tmp,file);}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        return true;
    }
    internal static void Prepare(ProcessStartInfo start,Pack p){
        if(!Install(p,false))return;

        start.Environment["EIGHTTOONE_TMP"]=Path.GetTempPath();
        start.Environment[Key]=Guid.NewGuid().ToString("N");
    }
    internal static async Task<int> Open(Process process,CancellationToken ct){
        if(!process.StartInfo.Environment.TryGetValue(Key,out var id)||!Guid.TryParseExact(id,"N",out _))
            throw new IOException("Перезапусти сборку с включённым модом 8to1 Invite.");
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"8to1-"+id));
        if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Проверь временную папку.");
        var token=Guid.NewGuid().ToString("N");
        string req=Path.Combine(dir.FullName,"request"), reply=Path.Combine(dir.FullName,token);
        try{
            File.WriteAllText(reply+".new",token,Encoding.ASCII);
            File.Move(reply+".new",req,true);
            for(int i=0;i<100&&!process.HasExited;i++){
                await Task.Delay(100,ct);
                if(!File.Exists(reply))continue;
                var text=File.ReadAllText(reply);
                if(text is "ERROR" or "UNSUPPORTED")throw new IOException("Открой мир через Esc → Открыть для сети и повтори приглашение.");
                if(text=="NO_WORLD")throw new IOException("Сначала загрузи одиночный мир.");
                if(text=="ALREADY_PUBLIC")throw new IOException("Мир уже открыт для сети. Выйди в меню, вернись в мир и пригласи друга без открытия для сети.");
                if(int.TryParse(text,out int port)&&port>0&&port<=65535&&WorldPort.Owned(process.Id,port))return port;
                throw new IOException("Не удалось подготовить локальный порт мира.");
            }
            throw new IOException("Мод 8to1 Invite не ответил. Вернись в игру и повтори приглашение.");
        }finally{
            try{File.Delete(req);File.Delete(reply);File.Delete(reply+".new");Directory.Delete(dir.FullName);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
