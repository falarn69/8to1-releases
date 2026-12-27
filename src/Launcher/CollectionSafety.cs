using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static IEnumerable<FileInfo> PackFiles(DirectoryInfo dir)
    {
        if(!dir.Exists)yield break;
        NoLink(dir.FullName);
        foreach(var entry in dir.EnumerateFileSystemInfos())
        {
            if(entry.Attributes.HasFlag(FileAttributes.ReparsePoint))continue;
            if(entry is FileInfo f)yield return f;
            else if(entry is DirectoryInfo sub)
                foreach(var child in PackFiles(sub))yield return child;
        }
    }

    async void DescribePack(Pack p,TextBlock label)
    {
        var last=cfg.History.TryGetValue(p.Id,out var stats)&&stats.Last!=default
            ?"Последний запуск  "+stats.Last.ToLocalTime().ToString("dd.MM.yyyy HH:mm"):"Ещё не запускалась";
        label.Text=last;
        try
        {
            var bytes=await Task.Run(()=>{ValidateFolder(p);return PackFiles(new DirectoryInfo(p.Folder)).Sum(f=>f.Length);});
            label.Text=last+"     /     Папка сборки  "+(bytes>=1073741824?$"{bytes/1073741824d:0.00} ГБ":$"{bytes/1048576d:0.0} МБ");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException){}
    }
    static async Task BackupBeforeChange(Pack p,IProgress<(string Text,double Percent)> progress,CancellationToken ct)
    {
        ValidateFolder(p);
        var saves=Path.Combine(p.Folder,"saves");
        PackArchive.PlainDirectory(saves);
        if(!Directory.Exists(saves))return;
        if(!Directory.EnumerateDirectories(saves).Any(x=>File.Exists(Path.Combine(x,"level.dat"))))return;
        await Snapshot(p,progress,ct);
    }

    void RemoveProfile(Pack p)
    {
        if(Busy||running){Notice("Сборка занята","Заверши загрузки и закрой игру.");return;}
        var body=Dialog("Убрать сборку?",750);
        body.Children.Add(Type(p.Name,22));
        body.Children.Add(Gap(Explain("«В архив» скроет сборку из списка и сохранит все файлы. Вернуть её можно через «Мои сборки → Архив»."),0,16));
        body.Children.Add(Gap(Explain("«В корзину» переместит туда всю папку сборки с модами и мирами. Перед этим 8to1 создаст отдельный ZIP распознанных миров. Общие файлы игры останутся на месте."),0,16));
        void Remove(bool recycle)
        {
            if(Busy||running||!cfg.Packs.Contains(p))return;
            if(!recycle){ArchiveProfile(p);return;}
            var confirm=Dialog("Переместить папку в корзину?");
            confirm.Children.Add(Explain(p.Folder+"\n\nСохранённые копии миров останутся в разделе «Архив»."));
            confirm.Children.Add(Gap(Line(ActionButton("Отмена",Dismiss,true),Gap(ActionButton("В корзину",()=>{
                if(Busy||running)return;
                Work("Удаление сборки",async (progress,ct)=>{
                    await Task.Run(()=>BackupBeforeChange(p,progress,ct),ct);
                    ct.ThrowIfCancellationRequested();
                    ValidateFolder(p);
                    if(Directory.Exists(p.Folder))
                    {
                        if(Directory.EnumerateFileSystemEntries(p.Folder,"*",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=0,IgnoreInaccessible=false})
                            .Any(x=>File.GetAttributes(x).HasFlag(FileAttributes.ReparsePoint)))throw new IOException("В папке обнаружена ссылка. Используй архив.");
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(p.Folder,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
                    }
                    ArchiveProfile(p,false);
                    return "Сборка удалена. Профиль и копии миров доступны в архиве.";
                });
            }),10)),0,20));
        }
        body.Children.Add(Gap(Line(ActionButton("В архив",()=>Remove(false),true),Gap(ActionButton("В корзину",()=>Remove(true)),10),Gap(ActionButton("Отмена",Dismiss),10)),0,20));
    }
    void ArchiveProfile(Pack p,bool show=true)
    {
        var old=cfg.Active;
        int pos=cfg.Packs.IndexOf(p);
        if(pos<0)return;
        cfg.Packs.RemoveAt(pos);cfg.Archived.Add(p);
        cfg.Active=ActivePack?.Id??"";
        if(!TrySave()){cfg.Packs.Insert(pos,p);cfg.Archived.Remove(p);cfg.Active=old;return;}
        if(show)Go(3);
    }
    void ArchivedProfiles()
    {
        var body=Dialog("Архив сборок",790);
        body.Children.Add(Explain("Верни сборку в библиотеку, чтобы открыть её миры или восстановить ZIP через «Копии миров»."));
        var list=List(body,cfg.Archived.Count==0 ? 56 : 300);
        body.Children.Add(Gap(ActionButton("Закрыть", Dismiss), 0, 12));
        if(cfg.Archived.Count==0)list.Children.Add(Gap(Text("Здесь пока пусто.",16,muted),0,16));
        foreach(var p in cfg.Archived.AsEnumerable().Reverse())
        {
            list.Children.Add(Item(PackIcon(p),p.Name,Directory.Exists(p.Folder)?"Все файлы оставлены на диске":"Только профиль и доступные копии","Вернуть",()=>{
                if(Busy||running){Notice("Сборка занята","Заверши загрузки и закрой игру.");return;}
                try
                {
                    ValidateFolder(p);
                    if(cfg.Packs.Any(x=>x.Id==p.Id))throw new IOException("Этот профиль уже в библиотеке.");
                    Directory.CreateDirectory(p.Folder);
                    var name=p.Name;
                    for(int i=2;cfg.Packs.Any(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));i++)name=p.Name[..Math.Min(40,p.Name.Length)]+" ("+i+")";
                    var restored=p with{Name=name};
                    var old=cfg.Active;
                    cfg.Archived.Remove(p);cfg.Packs.Add(restored);cfg.Active=p.Id;
                    if(!TrySave()){cfg.Packs.Remove(restored);cfg.Archived.Add(p);cfg.Active=old;return;}
                    Manage(restored);
                }
                catch(Exception e){Notice("Восстановление",SafeMessage(e));}
            }));
        }
    }
    static string Report(Pack p,int? exit)
    {
        ValidateFolder(p);
        var hint=ExitHint(p,DateTime.MinValue).Split('\n')[0];
        var mods=Path.Combine(p.Folder,"mods");
        PackArchive.PlainDirectory(mods);
        var count=Directory.Exists(mods)?Directory.EnumerateFiles(mods,"*.jar").Count():0;
        // Only fixed diagnostic categories and validated numeric metadata leave the launcher.
        var version=System.Text.RegularExpressions.Regex.IsMatch(p.Version,@"^\d+(\.\d+){1,2}$")?p.Version:"другая";
        return $"8to1 {typeof(MainWindow).Assembly.GetName().Version}\nMinecraft {version}\n{Loader(p)}\nАктивных модов {count}\nКод выхода {exit?.ToString()??"нет"}\n{hint}";
    }
    void ExportReport(Pack p)
    {
        try
        {
            var file=new Microsoft.Win32.SaveFileDialog{FileName="8to1-report.txt",Filter="TXT|*.txt"};
            if(file.ShowDialog(this)!=true)return;
            File.WriteAllText(file.FileName,Report(p,cfg.History.GetValueOrDefault(p.Id)?.ExitCode));
            Notice("Отчёт сохранён","Включены версия, загрузчик, число модов, код выхода и подсказка. Исходный журнал и данные профиля не включены.");
        }
        catch(Exception ex){Notice("Отчёт",SafeMessage(ex));}
    }
}
