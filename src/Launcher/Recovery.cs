using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static HealthReport CheckPack(Pack p,bool deep=false)
    {
        ValidateFolder(p);
        return Health.Scan(p,IdentifyMod,deep);
    }

    PlayStats StatsFor(Pack p)
    {
        if(!cfg.History.TryGetValue(p.Id,out var stats))cfg.History[p.Id]=stats=new();
        return stats;
    }

    static void RecordChanges(PlayStats stats,Dictionary<string,string> files)
    {
        if(stats.Seen!=null)
        {
            var changes=files.Where(x=>stats.Seen.GetValueOrDefault(x.Key)!=x.Value)
                .Select(x=>(stats.Seen.ContainsKey(x.Key)?"Изменён   ":"Добавлен   ")+x.Key)
                .Concat(stats.Seen.Keys.Except(files.Keys).Select(x=>"Убран   "+x)).ToArray();
            if(changes.Length==0)return;
            stats.Changes=changes.Select(x=>$"{DateTime.Now:dd.MM HH:mm}   {x}").Concat(stats.Changes).Take(100).ToList();
        }
        stats.Seen=files;
    }

    async void HealthBadge(Pack p,Button button)
    {
        try
        {
            int page=generation;
            var report=await Task.Run(()=>CheckPack(p));
            if(page!=generation||!cfg.Packs.Contains(p))return;
            bool queued=cfg.PlannedMods.GetValueOrDefault(p.Id)?.Count>0;
            string label=report.Issues.Count>0?report.Status:queued?"Моды в очереди":report.Files.Count==0?"Диагностика":"Моды в порядке";
            button.Content=Text(label,15,report.Issues.Count==0?(queued||report.Files.Count==0?ink:C(Light?"17683A":"9AEBA1")):
                report.Issues.Any(x=>x.Error)?C(Light?"96243A":"FF9999"):brandColor);
            button.ToolTip="Диагностика и история изменений";
            if(!Busy&&!running)
            {
                var stats=StatsFor(p);
                var previous=stats.Seen;
                RecordChanges(stats,report.Files);
                if(previous!=stats.Seen)Save();
            }
        }
        catch(Exception){button.ToolTip="Открой диагностику для подробностей";}
    }

    StackPanel DoctorProgress(string message)
    {
        var fox=Sharp(Camp.Fox(true,cfg.Fox.Coat,1),88);
        var tool=new Pixels(16,16);
        for(int i=0;i<10;i++)
        {
            tool.Rect(2+i,11-i,3,3,0x382233);
            tool.Rect(3+i,12-i,1,1,0xE99B57);
        }
        tool.Rect(7,1,7,5,0x273047);
        tool.Rect(8,2,5,2,0xDBF5FF);
        tool.Rect(9,4,5,1,0x669EBF);
        tool.Rect(12,4,3,4,0x273047);
        tool.Rect(13,4,1,3,0xA6C3D7);
        var hammer=Sharp(tool.Image(),38);
        hammer.RenderTransformOrigin=new Point(.2,.8);
        var angle=new System.Windows.Media.RotateTransform();
        hammer.RenderTransform=angle;
        if(!cfg.Lite&&!cfg.Fox.ReducedMotion)
        {
            var motion=new System.Windows.Media.Animation.DoubleAnimation(-24,18,TimeSpan.FromMilliseconds(430))
                {AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever};
            hammer.Loaded+=(_,_)=>angle.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty,motion);
            hammer.Unloaded+=(_,_)=>angle.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty,null);
        }
        return Line(fox,hammer,Gap(Explain(message),18));
    }

    async void Preflight(Pack p,Action proceed)
    {
        if(Busy||running||operation!=null)return;
        var body=Dialog("Проверка сборки");
        body.Children.Add(DoctorProgress("Читаю описания модов…"));
        body.Children.Add(Gap(ActionButton("Отмена",Dismiss),0,15));
        var window=popup;
        try
        {
            var report=await Task.Run(()=>CheckPack(p));
            if(window!=popup||!cfg.Packs.Contains(p))return;
            var stats=StatsFor(p);
            RecordChanges(stats,report.Files);
            Save();
            if(report.Issues.Any(i=>i.Error)||stats.Failures>=2||cfg.PlannedMods.GetValueOrDefault(p.Id)?.Count>0)
                ShowHealth(p,report,proceed);
            else {Dismiss();proceed();}
        }
        catch(Exception e){if(window==popup)Notice("Проверка сборки",SafeMessage(e));}
    }

    async void Diagnose(Pack p,string? crash=null)
    {
        var panel=Dialog("Диагностика   /   "+p.Version);
        panel.Children.Add(DoctorProgress("Проверяю архивы и контрольные суммы…"));
        panel.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,15));
        var window=popup;
        try
        {
            var result=await Task.Run(()=>CheckPack(p,true));
            if(window!=popup||!cfg.Packs.Contains(p))return;
            var stats=StatsFor(p);
            if(!Busy&&!running){RecordChanges(stats,result.Files);Save();}
            ShowHealth(p,result,null,crash);
        }
        catch(Exception e){if(window==popup)Notice("Диагностика",(crash??"")+"\n"+SafeMessage(e));}
    }

    void ShowHealth(Pack p,HealthReport report,Action? proceed=null,string? crash=null)
    {
        var stats=StatsFor(p);
        int queued=cfg.PlannedMods.GetValueOrDefault(p.Id)?.Count??0;
        var body=Dialog(crash!=null?"Игра завершилась с ошибкой":stats.Failures>=2?"Повторные вылеты":queued>0?"Ожидают скачивания   /   "+queued:"Диагностика   /   "+report.Status,940);
        var list=List(body,350);
        void Note(string message)=>list.Children.Add(Gap(Explain(message),0,5,12,10));
        void Option(string label,Action action)=>list.Children.Add(Gap(ActionButton(label,action),0,0,0,12));
        Note($"{p.Name}   /   {Loader(p)} {p.Version}   /   Модов  {report.Files.Count}   /   ОЗУ  {RamGB} ГБ");
        if(crash!=null)list.Children.Add(Gap(Box(Explain(crash,ink),12),0,0,12,12));
        else if(stats.ExitCode is not null and not 0)Note("Последний вылет   /   "+ExitHint(p,stats.Last.ToUniversalTime().AddSeconds(-3)));
        if(stats.Failures>=2)Note("Несколько вылетов подряд. Попробуй запуск без шейдеров или последних добавленных модов.");
        if(queued>0)
        {
            Note("В очередь добавлены моды, которых пока нет в игре. Скачай их перед запуском.");
            Option("Скачать моды и зависимости",()=>DownloadPlanned(p));
        }
        if(report.Issues.Count==0)Note("В описаниях модов явных проблем не найдено. Некоторые ошибки проявляются только в игре.");
        var knownFiles=report.Issues.Count==0?[]:ContentFiles.Read(p.Folder);
        var dependencies=new HashSet<string>();
        foreach(var issue in report.Issues)
        {
            list.Children.Add(Gap(Explain((issue.Error?"Ошибка   /   ":"Проверь   /   ")+issue.Message,issue.Error?brandColor:ink),0,8,16,8));
            if(issue.Project!=null && dependencies.Add(issue.Project))
                Option("Установить зависимость",()=>ConfirmRepair(p,"Скачать с Modrinth библиотеку и обязательные зависимости?\n"+issue.Message,[],issue.Project));
            if(issue.File is {} name)
            {
                var actions=Line(ActionButton("Отключить",()=>ConfirmRepair(p,"Отключить "+name+"?",[name])));
                var item=knownFiles.FirstOrDefault(f=>f.path=="mods/"+name&&f.Source.Length>0);
                if(item!=null && !issue.Message.StartsWith("Дубликат"))
                    actions.Children.Add(Gap(ActionButton("Подобрать заново",()=>ConfirmRepair(p,"Заменить "+name+" совместимым выпуском с Modrinth?",[name],item.Project)),10));
                list.Children.Add(Gap(actions,0,0,0,12));
            }
        }
        var recent=stats.Working!=null?report.Files.Keys.Except(stats.Working.Keys).ToArray():[];
        if(recent.Length>0)
            Option($"Отключить новые моды ({recent.Length})",()=>ConfirmRepair(p,"После успешного запуска добавлены файлы:\n"+string.Join("\n",recent),recent));
        if(stats.Working==null && stats.Failures>=2 && report.Files.Count>0)
        {
            Note("Ещё нет успешного запуска. Проверь последние моды по дате файла.");
            foreach(var file in report.Files.Keys.Take(3))
            {
                string shortName=file.Length>54?file[..51]+"…":file;
                Option("Отключить   /   "+shortName,()=>ConfirmRepair(p,"Отключить "+file+"?",[file]));
            }
        }
        if(ShaderConfig.Current(p.Folder)!="")Option("Отключить шейдеры Iris",()=>ConfirmRepair(p,"Выключить шейдеры Iris?",[],shaders:true));
        var max=GameEngine.Memory(p.Args).Maximum;
        Note($"Память Java   /   текущий лимит {max} МБ. Java для версии игры подбирается при проверке файлов.");
        if(max!=SuggestedMemory*1024)Option($"Выделить {SuggestedMemory} ГБ",()=>ConfirmRepair(p,$"Установить лимит Java {SuggestedMemory} ГБ?",[],memory:SuggestedMemory));
        var buttons=Line(ActionButton("История",()=>HealthHistory(p)),Gap(ActionButton("Файлы и журнал",()=>Diagnostics(p)),8),
            Gap(ActionButton("Закрыть",Dismiss),8));
        if(!Busy&&!running)buttons.Children.Add(Gap(ActionButton(proceed!=null?"Запустить всё равно":"Запустить",()=>{Dismiss();if(proceed!=null)proceed();else RunGame(p,true);},true),8));
        body.Children.Add(Gap(buttons,0,16));
    }

    void HealthHistory(Pack p)
    {
        var stats=StatsFor(p);
        var panel=Dialog("История сборки",860);
        var list=List(panel,320);
        list.Children.Add(Explain(stats.Success==default?"Успешных завершений пока не записано.":$"Последний запуск без вылета   /   {stats.Success:dd.MM.yyyy HH:mm}"));
        list.Children.Add(Gap(Explain("Время показывает, когда лаунчер обнаружил изменение. Список хранит 100 последних записей."),0,9));
        foreach(var change in stats.Changes)list.Children.Add(Gap(Explain(change,ink),0,10));
        var actions=Line(ActionButton("Назад",()=>Diagnose(p)),Gap(ActionButton("Закрыть",Dismiss),8));
        if(stats.RestoreId!=null)actions.Children.Add(Gap(ActionButton("Откатить исправление",()=>ConfirmRepair(p,
            "Вернуть моды, список файлов, настройки Iris и лимит Java из копии? Текущее состояние также будет сохранено.",[],restore:true)),8));
        panel.Children.Add(Gap(actions,0,16));
    }

    sealed record RepairData(string Args,List<string> Projects,string Version,string Loader,Dictionary<string,long> Inventory);
    static Dictionary<string,long> Inventory(string root)=>RepairFiles(root)
        .ToDictionary(name=>name,name=>new FileInfo(Path.Combine(root,name)).Length,StringComparer.OrdinalIgnoreCase);
    static IEnumerable<string> RepairFiles(string root)
    {
        PackArchive.PlainDirectory(root);
        var mods=Path.Combine(root,"mods");
        PackArchive.PlainDirectory(mods);
        if(Directory.Exists(mods))
            foreach(var path in Directory.EnumerateFiles(mods))
                if(path.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)||path.EndsWith(".jar.disabled",StringComparison.OrdinalIgnoreCase))
                {
                    NoLink(path);
                    yield return Path.Combine("mods",Path.GetFileName(path));
                }
        foreach(string name in new[]{".8to1-content.json",Path.Combine("config","iris.properties")})
        {
            string path=Path.Combine(root,name);
            PackArchive.PlainDirectory(Path.GetDirectoryName(path)!);
            if(File.Exists(path)){NoLink(path);yield return name;}
        }
    }

    static void CopyRepairState(string from,string to,CancellationToken token)
    {
        var files=RepairFiles(from).ToArray();
        foreach(var name in files)
        {
            token.ThrowIfCancellationRequested();
            string target=Path.Combine(to,name);
            PackArchive.PlainDirectory(Path.GetDirectoryName(target)!);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if(File.Exists(target))NoLink(target);
            string tmp=target+"."+Guid.NewGuid().ToString("N")+".part";
            try {File.Copy(Path.Combine(from,name),tmp);File.Move(tmp,target,true);}
            finally {File.Delete(tmp);}
        }
        foreach(var extra in RepairFiles(to).Except(files,StringComparer.OrdinalIgnoreCase).ToArray())
            File.Delete(Path.Combine(to,extra));
    }

    void ConfirmRepair(Pack p,string text,string[] disable,string? project=null,bool shaders=false,int memory=0,bool restore=false)
    {
        var panel=Dialog(restore?"Восстановление":"Исправить сборку?",810);
        List(panel,175).Children.Add(Explain(text,ink));
        panel.Children.Add(Explain("Сначала сохраним копию модов и настроек. Вернуться можно через «История». Перед загрузкой мира проверь, что все нужные моды включены."));
        panel.Children.Add(Gap(Line(ActionButton("Отмена",()=>Diagnose(p)),Gap(ActionButton("Применить",()=>
        {
            if(Busy||running||!cfg.Packs.Contains(p)){Notice("Сборка занята","Заверши загрузки и закрой игру.");return;}
            Work("Исправление   /   "+p.Name,async(progress,ct)=>
            {
                ValidateFolder(p);
                var stats=StatsFor(p);
                var root=Path.Combine(BackupDir(p),"repairs");
                PackArchive.PlainDirectory(root);
                var id=Guid.NewGuid().ToString("N");
                var backup=Path.Combine(root,id);
                Directory.CreateDirectory(backup);
                var data=new RepairData(p.Args,[..cfg.Projects.GetValueOrDefault(p.Id,[])],p.Version,p.Kind,Inventory(p.Folder));
                var oldId=stats.RestoreId;
                var index=cfg.Packs.IndexOf(p);
                progress.Report(("Создаю резервную копию",-1));
                await Task.Run(()=>CopyRepairState(p.Folder,backup,ct),ct);
                File.WriteAllText(Path.Combine(backup,"state.json"),JsonSerializer.Serialize(data));
                var next=p;
                if(index<0)throw new IOException("Сборка изменилась.");
                try
                {
                    if(restore)
                    {
                        if(!Guid.TryParseExact(oldId,"N",out _))throw new IOException("Нет сохранённой копии.");
                        var previous=Path.Combine(root,oldId!);
                        PackArchive.PlainDirectory(previous);
                        var state=Path.Combine(previous,"state.json");
                        NoLink(state);
                        var saved=JsonSerializer.Deserialize<RepairData>(File.ReadAllText(state));
                        if(saved==null||saved.Version!=p.Version||saved.Loader!=p.Kind)throw new IOException("Копия принадлежит другой версии сборки.");
                        var inventory=Inventory(previous);
                        if(saved.Inventory==null || saved.Inventory.Count!=inventory.Count || saved.Inventory.Any(entry=>inventory.GetValueOrDefault(entry.Key,-1)!=entry.Value))
                            throw new IOException("Копия неполная. Восстановление отменено.");
                        GameEngine.Memory(saved.Args);
                        await Task.Run(()=>CopyRepairState(previous,p.Folder,ct),ct);
                        next=p with{Args=saved.Args};
                        cfg.Projects[p.Id]=saved.Projects;
                    }
                    else
                    {
                        foreach(var file in disable)
                        {
                            var path=Path.Combine(p.Folder,"mods",file);
                            NoLink(path);
                            if(project!=null)
                            {
                                File.Move(path,Path.Combine(backup,"replaced.jar.bak"));
                                ContentFiles.Record(p.Folder,[],["mods/"+file]);
                            }
                            else File.Move(path,path+".disabled");
                        }
                        if(shaders)ShaderConfig.Select(p.Folder,"");
                        if(memory>0)next=p with{Args=$"-Xmx{memory}G"};
                        if(project!=null)
                        {
                            var added=await ModInstaller.Batch(p,[project],new TransferProgress(progress),ct);
                            cfg.Projects[p.Id]=data.Projects.Concat(added).Distinct().ToList();
                        }
                    }
                    cfg.Packs[index]=next;
                    stats.RestoreId=id;
                    if(!TrySave())throw new IOException("Не удалось сохранить изменения.");
                }
                catch
                {
                    cfg.Packs[index]=p;
                    cfg.Projects[p.Id]=data.Projects;
                    stats.RestoreId=oldId;
                    await Task.Run(()=>CopyRepairState(backup,p.Folder,CancellationToken.None));
                    throw;
                }
                var changed=await Task.Run(()=>CheckPack(next).Files);
                RecordChanges(stats,changed);
                stats.Changes.Insert(0,$"{DateTime.Now:dd.MM HH:mm}   "+(restore?"Восстановлена копия":"Применено исправление"));
                Save();
                if(popup==null && IsLoaded && (route.PageId==9 && route.Id==next.Id || current==0))
                {
                    if(route.PageId==9)Manage(next);
                    Diagnose(next);
                }
                return "Изменения сохранены. Откат доступен через историю.";
            });
        },true),10)),0,16));
    }
}