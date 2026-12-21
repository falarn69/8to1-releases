#if INSPECT
using System.IO;
namespace LauncherLab;
public partial class MainWindow
{
    async Task TestLoaders(Action<string> log)
    {
        foreach(var version in new[]{"26.4.1","1.21.1","1.16.5","1.17.1"})
        foreach(string kind in new[]{"forge","neoforge"}){
            if(kind=="neoforge" && version is "1.16.5" or "1.17.1")continue;
            log("Testing "+kind+" "+version);
            var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../library"));
            if(!Directory.Exists(Path.Combine(root,"runtime")))throw new Exception("Test root missing");
            var id=Guid.NewGuid().ToString("N");
            var p=new Pack(kind,version,Instance(root,id),"",false,id,kind);
            Directory.CreateDirectory(p.Folder);
            var reporter=new Progress<(string Text,double Percent)>(x=>{if(x.Percent>=68||x.Percent<4)log(x.Text);});
            await GameEngine.InstallAsync(root,p,reporter,default);
            if(!Installed(p))throw new Exception("Stamp missing");
            log(version+" "+kind+" "+GameEngine.Pinned(p)+" OK");
        }
    }
}
#endif
