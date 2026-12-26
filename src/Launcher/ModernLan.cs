using System.IO;
namespace LauncherLab;
public partial class MainWindow
{
    static readonly HashSet<string> LanVersions=new("1.12.1/forge 1.12.2/forge 1.12/forge 1.19.4/fabric 1.20.1/fabric 1.20.1/forge 1.20.1/neoforge 1.20.2/fabric 1.20.2/forge 1.20.2/neoforge 1.20.3/fabric 1.20.3/forge 1.20.3/neoforge 1.20.4/fabric 1.20.4/forge 1.20.4/neoforge 1.20.5/fabric 1.20.5/forge 1.20.5/neoforge 1.20.6/fabric 1.20.6/forge 1.20.6/neoforge 1.20/fabric 1.20/forge 1.20/neoforge 1.21.1/fabric 1.21.1/forge 1.21.1/neoforge 1.21.10/fabric 1.21.10/forge 1.21.10/neoforge 1.21.11/fabric 1.21.11/forge 1.21.11/neoforge 1.21.2/fabric 1.21.2/forge 1.21.2/neoforge 1.21.3/fabric 1.21.3/forge 1.21.3/neoforge 1.21.4/fabric 1.21.4/forge 1.21.4/neoforge 1.21.5/fabric 1.21.5/forge 1.21.5/neoforge 1.21.6/fabric 1.21.6/forge 1.21.6/neoforge 1.21.7/fabric 1.21.7/forge 1.21.7/neoforge 1.21.8/fabric 1.21.8/forge 1.21.8/neoforge 1.21.9/fabric 1.21.9/forge 1.21.9/neoforge 1.21/fabric 1.21/forge 1.21/neoforge 26.1.1/fabric 26.1.1/forge 26.1.1/neoforge 26.1.2/fabric 26.1.2/forge 26.1.2/neoforge 26.1/fabric 26.1/forge 26.1/neoforge 26.2/fabric 26.2/forge 26.2/neoforge 26.3/fabric 26.3/forge 26.3/neoforge 26.4.1/fabric 26.4.1/forge 26.4.1/neoforge 26.4/fabric 26.4/forge 26.4/neoforge".Split(' '));
    static bool ModernLan(string version,string loader)=>!(version=="1.12.2"&&loader=="forge")&&LanVersions.Contains(version+"/"+loader);
    static bool DirectPack(string version,string loader)=>ModernLan(version,loader)||
        (WorldBridge.Module(version,loader)!=null&&GameEngine.Supports(version,loader));
    static async Task PrepareLan(Pack p,CancellationToken ct){
        if(SteamPack(p)){await LanSupport.Install(p.Folder,ct);return;}
        ct.ThrowIfCancellationRequested();
        if(!ModernLan(p.Version,p.Kind)){WorldBridge.Install(p,true);return;}
        var dir=Path.Combine(p.Folder,"mods");
        if(Directory.Exists(dir)&&Directory.EnumerateFiles(dir).Any(f=>Path.GetFileName(f).StartsWith("lanserverproperties",StringComparison.OrdinalIgnoreCase)&&f.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)))
            throw new IOException("Отключи старый LAN Server Properties, чтобы установить LAN Properties.");
        await ModInstaller.InstallAsync("deYSo63V","mod",p.Version,p.Kind,p.Folder,new Progress<string>(),ct);
        WorldBridge.Install(p,true);
    }
}
