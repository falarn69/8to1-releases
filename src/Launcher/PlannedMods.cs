using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    readonly HashSet<string> installingLists=new();
    bool Planned(Pack? pack,string project)=>pack!=null && cfg.PlannedMods.GetValueOrDefault(pack.Id)?.ContainsKey(project)==true;

    void PlanMod(Pack? pack,string project,string title,string[] versions,Action changed)
    {
        bool Eligible(Pack p)=>!p.Standalone && p.Kind!="vanilla" && !GameEngine.IsHistorical(p.Version)
            && (versions.Length==0 || versions.Contains(p.Version));
        if(pack==null || !Eligible(pack))
        {
            var body=Dialog("Добавить в сборку",740);
            body.Children.Add(Explain(title+"   /   Выбери сборку с подходящей версией Minecraft и загрузчиком модов."));
            var list=List(body,230);
            foreach(var p in cfg.Packs.Where(Eligible))
            {
                bool planned=Planned(p,project);
                var b=Item(PackIcon(p),p.Name,Loader(p)+"  /  "+p.Version,planned?"Добавлено":"Добавить",()=>
                    PlanMod(p,project,title,versions,()=>{Dismiss();Manage(p);}));
                b.IsEnabled=!planned;list.Children.Add(b);
            }
            body.Children.Add(Line(ActionButton("Создать сборку",()=>StartPack()),Gap(ActionButton("Отмена",Dismiss),10)));
            return;
        }
        if(!cfg.PlannedMods.TryGetValue(pack.Id,out var mods))cfg.PlannedMods[pack.Id]=mods=new();
        if(mods.TryAdd(project,title) && !TrySave()){mods.Remove(project);return;}
        changed();
        CheckPlannedMod(pack,project,title);
    }

    async void CheckPlannedMod(Pack pack,string project,string title)
    {
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var choices=await ModInstaller.Choices(project,pack.Version,pack.Kind,timeout.Token);
            if(!Planned(pack,project)||!cfg.Packs.Contains(pack)||!IsLoaded)return;
            if(choices.Length==0)
            {
                Notify(title,"Нет файла для "+Loader(pack)+" "+pack.Version+". Убери мод из очереди или выбери другую сборку.",true);
                return;
            }
            var suggestion=Suggestions(pack).FirstOrDefault(m=>m.Project==project);
            if(suggestion!=null && BlockReason(suggestion,LocalJars(pack)) is {} reason)
                Notify(title,reason+". Проверь список модов перед загрузкой.",true);
        }
        catch(Exception e)
        {
            if(Planned(pack,project)&&IsLoaded)Notify(title,"Совместимость будет проверена при скачивании. "+SafeMessage(e),true);
        }
    }

    void PlannedRows(StackPanel items,Pack p)
    {
        if(!cfg.PlannedMods.TryGetValue(p.Id,out var mods)||mods.Count==0)return;
        var download=ActionButton("Скачать всё  ("+mods.Count+")",()=>DownloadPlanned(p),true);
        download.IsEnabled=!installingLists.Contains(p.Id);
        items.Children.Add(Gap(Line(download,Gap(Text("Зависимости скачаются автоматически. Моды выполняют код при запуске игры.",14,muted),14)),0,0,0,10));
        foreach(var (id,title) in mods)
        {
            var row=Item("crystal",title,"Ожидает скачивания","Убрать",()=>
            {
                if(installingLists.Contains(p.Id))return;
                mods.Remove(id);
                if(!TrySave())mods[id]=title;
                Manage(p);
            });
            row.IsEnabled=!installingLists.Contains(p.Id);
            items.Children.Add(row);
        }
    }

    void DownloadPlanned(Pack p)
    {
        if(Busy || running){Notice("Сборка занята","Заверши загрузки и закрой игру перед установкой модов.");return;}
        if(operation!=null || waitingClose || !cfg.PlannedMods.TryGetValue(p.Id,out var mods)||mods.Count==0)return;
        var ids=mods.Keys.ToArray();

        Work(p.Name+"  /  Моды ("+ids.Length+")",async(progress,ct)=>
        {
            if(!cfg.Packs.Contains(p) || !installingLists.Add(p.Id))
                throw new System.IO.IOException("Открой актуальную сборку и повтори загрузку.");
            try
            {
                ValidateFolder(p);
                var remaining=ids.Where(mods.ContainsKey).ToArray();
                var errors=new List<string>();
                int done=0;
                foreach(var id in remaining)
                {
                    ct.ThrowIfCancellationRequested();
                    string title=mods[id];
                    progress.Report(($"{done+errors.Count+1}/{remaining.Length}  ·  {title}",-1));
                    string[] added;
                    try
                    {
                        added=await ModInstaller.Batch(p,[id],new TransferProgress(progress),ct);
                    }
                    catch(Exception ex) when(!ct.IsCancellationRequested && ex is not OutOfMemoryException)
                    {
                        errors.Add(title+" — "+SafeMessage(ex));
                        continue;
                    }
                    cfg.Projects[p.Id]=cfg.Projects.GetValueOrDefault(p.Id,[]).Concat(added).Distinct().ToList();
                    mods.Remove(id);
                    done++;
                    if(!TrySave())throw new System.IO.IOException("Проверь свободное место и доступ к настройкам.");
                }
                ct.ThrowIfCancellationRequested();
                if(errors.Count!=0)throw new ModQueueError($"Установлено {done} из {remaining.Length}. В очереди осталось: {errors.Count}.\n\n"+string.Join("\n",errors),done);
                return done==0?"Очередь уже обработана.":"Установлено модов из очереди: "+done;
            }
            finally
            {
                installingLists.Remove(p.Id);

            }
        });
    }
}
