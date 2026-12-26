using System.Diagnostics;
using System.IO;
using System.Text;
namespace LauncherLab;

internal static class WorldBridge
{
    const string Key="EIGHTTOONE_INVITE";
    internal static void Prepare(ProcessStartInfo start,Pack p){
        if(p.Version!="1.12.2"||p.Kind!="forge")return;
        if(!Directory.Exists(Path.Combine(p.Folder,"mods"))||!Directory.EnumerateFiles(Path.Combine(p.Folder,"mods"),"lanserverproperties*.jar").Any())return;
        var dir=Directory.CreateDirectory(Path.Combine(p.Folder,"mods"));
        if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Проверь папку mods.");
        var file=Path.Combine(dir.FullName,"8to1-invite-1.0.jar");
        if(File.Exists(file+".disabled"))return;
        using var jar=typeof(WorldBridge).Assembly.GetManifestResourceStream("InviteBridge.jar")!;
        using var mem=new MemoryStream();jar.CopyTo(mem);
        if(File.Exists(file)){
            if(new FileInfo(file).Length!=mem.Length||!File.ReadAllBytes(file).SequenceEqual(mem.ToArray()))
                throw new IOException("В папке mods уже есть другой файл 8to1-invite-1.0.jar.");
        }else{
            var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{File.WriteAllBytes(tmp,mem.ToArray());File.Move(tmp,file);}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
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
