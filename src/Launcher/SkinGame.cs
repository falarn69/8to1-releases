using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json.Nodes;

namespace LauncherLab;

public partial class MainWindow
{
    static bool SkinMatches(Pack pack,string nick,byte[] pixels,bool slim)
    {
        try
        {
            ValidateFolder(pack);
            var folder=Path.Combine(pack.Folder,"CustomSkinLoader");
            var png=Path.Combine(folder,"LocalSkin","skins",nick+".png");
            var config=Path.Combine(folder,"CustomSkinLoader.json");
            var mods=Path.Combine(pack.Folder,"mods");
            PackArchive.PlainDirectory(Path.GetDirectoryName(png)!);
            PackArchive.PlainDirectory(mods);
            if(!File.Exists(png)||!File.Exists(config)||new FileInfo(config).Length>1048576 ||
               new FileInfo(png).LinkTarget!=null||new FileInfo(config).LinkTarget!=null||
               !Directory.Exists(mods)||!Directory.EnumerateFiles(mods,"*CustomSkinLoader*.jar").Any())return false;
            var first=JsonNode.Parse(File.ReadAllText(config))?["loadlist"]?.AsArray().FirstOrDefault();
            return first?["name"]?.ToString()=="8to1" && first["type"]?.ToString()=="Legacy" &&
                first["skin"]?.ToString()=="LocalSkin/skins/{USERNAME}.png" &&
                first["model"]?.ToString()==(slim?"slim":"default") && pixels.SequenceEqual(ReadSkin(png));
        }
        catch(Exception){return false;}
    }

    void SkinTarget() => SkinTarget(false);

    void SkinTarget(bool imported)
    {
        var nick=auth.Current is {IsValid:true} acc ? acc.Username : cfg.Nickname.Trim();
        if(!GameEngine.IsValidNickname(nick) || System.Text.RegularExpressions.Regex.IsMatch(nick,@"^(CON|AUX|NUL|PRN|COM\d|LPT\d)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            Notice("Проверь ник","Выбери другой ник на главной странице.");return;
        }
        var body=Dialog(imported ? "Скин с Ely.by сохранён" : "Скин в игре",740);
        body.Children.Add(Explain($"Применить скин для {nick}? Выбери сборку ниже.\nЕсли нужно, скачаем мод CustomSkinLoader с Modrinth. Локальный скин получит приоритет на этом ПК. После установки перезапусти игру."));
        var list=List(body,210);
        foreach(var pack in cfg.Packs.Where(p=>p.Kind!="vanilla" && Directory.Exists(p.Folder)).OrderByDescending(p=>p.Id==cfg.Active))
        {
            var applied=SkinMatches(pack,nick,previewPixels??PilotSkin(),thinArms);
            var description=Loader(pack)+" "+pack.Version;
            var button=ActionButton((pack.Name==description?description:pack.Name+"  /  "+description)+(applied?"  /  Применён":""),()=>{
                var skin=previewPixels??PilotSkin();
                bool slim=thinArms;
                Dismiss();
                Work("Скин  /  "+pack.Name,(progress,ct)=>ApplySkin(pack,nick,skin,slim,progress,ct));
            },pack.Id==cfg.Active);
            button.IsEnabled=!applied;
            list.Children.Add(Gap(button,0,10));
        }
        if(list.Children.Count==0)list.Children.Add(Explain("Установи сборку с Fabric, Forge или NeoForge. Для обычной версии этот способ недоступен."));
        body.Children.Add(Gap(ActionButton(imported?"Пока только примерить":"Назад",Dismiss),0,12));
    }

    async Task<string> ApplySkin(Pack pack,string nick,byte[] pixels,bool slim,IProgress<(string Text,double Percent)> progress,CancellationToken ct)
    {
        ValidateFolder(pack);
        if(!GameEngine.IsValidNickname(nick) || System.Text.RegularExpressions.Regex.IsMatch(nick,@"^(CON|AUX|NUL|PRN|COM\d|LPT\d)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new InvalidDataException("Проверь ник.");
        var root=Path.Combine(pack.Folder,"CustomSkinLoader");
        var folder=Path.Combine(root,"LocalSkin","skins");
        PackArchive.PlainDirectory(folder);
        var config=Path.Combine(root,"CustomSkinLoader.json");
        var png=Path.Combine(folder,nick+".png");
        foreach(var file in new[]{config,png})
            if(new FileInfo(file).LinkTarget!=null)throw new IOException("Ссылка в папке скинов.");
        JsonObject settings=new();
        if(File.Exists(config))
        {
            if(new FileInfo(config).Length>1048576)throw new IOException("Слишком большой файл настроек CustomSkinLoader.");
            settings=JsonNode.Parse(File.ReadAllText(config))?.AsObject()??throw new InvalidDataException("Проверь настройки CustomSkinLoader.");
        }
        settings["loadlist"]??=new JsonArray(new JsonObject{["name"]="Mojang",["type"]="MojangAPI"});
        var order=settings["loadlist"]!.AsArray();
        var local=order.OfType<JsonObject>().FirstOrDefault(n=>n["name"]?.ToString()=="8to1");
        if(local!=null)order.Remove(local);
        order.Insert(0,new JsonObject { ["name"]="8to1",["type"]="Legacy",["skin"]="LocalSkin/skins/{USERNAME}.png",["model"]=slim?"slim":"default" });
        var tracked=new List<string>();
        await ModInstaller.InstallAsync("idMHQ4n2","mod",pack.Version,pack.Kind,pack.Folder,new TransferProgress(progress),ct,tracked);
        cfg.Projects[pack.Id]=cfg.Projects.GetValueOrDefault(pack.Id,[]).Concat(tracked).Distinct().ToList();
        Save();
        ct.ThrowIfCancellationRequested();
        PackArchive.PlainDirectory(folder);
        Directory.CreateDirectory(folder);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,pixels,256)));
        using var buffer=new MemoryStream();
        encoder.Save(buffer);
        Write(png,buffer.ToArray());
        Write(config,System.Text.Encoding.UTF8.GetBytes(settings.ToJsonString(new(){WriteIndented=true})));
        return $"Скин для {nick} установлен. Перезапусти сборку {pack.Name}.";
        static void Write(string path,byte[] data)
        {
            var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))f.Write(data);
                if(File.Exists(path))
                {
                    if(new FileInfo(path).Length==data.Length && File.ReadAllBytes(path).SequenceEqual(data))return;
                    File.Replace(temp,path,File.Exists(path+".bak")?null:path+".bak");
                }
                else File.Move(temp,path);
            }
            finally{File.Delete(temp);}
        }
    }
}
