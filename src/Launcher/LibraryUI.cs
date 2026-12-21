using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LauncherLab;

public partial class MainWindow
{
    StackPanel LibraryNav(int active)
    {
        var nav = Line();
        foreach(var (page,label) in new[]{(1,"Версии"),(3,"Мои сборки"),(2,"Каталог"),(5,"Загрузки")})
        {
            var b=ActionButton(label,()=>Go(page),active==page);
            nav.Children.Add(Gap(b,7));
        }
        return nav;
    }

    Brush Good => Light ? C("126755") : C("79E2BE");
    Border Badge(string label,bool ok)
    {
        var t=Text(label,14,ok?Good:muted);
        return new Border { Child=t,Background=ok?(Light?C("D6F4E9"):C("203E40")):surface,
            Padding=new Thickness(10,6,10,6),VerticalAlignment=VerticalAlignment.Center };
    }

    Pack[] Matches(string version,string loader) => cfg.Packs
        .Where(p=>p.Standalone && p.Version==version && p.Kind==loader)
        .OrderByDescending(p=>p.Id==cfg.Active).ThenByDescending(Installed).ToArray();

    void OpenVersion(string version,string loader)
    {
        var matches=Matches(version,loader);
        if(matches.Length==0){Edit(new Pack(LoaderName(loader)+" "+version,version,cfg.Folder,"",loader=="fabric",ModLoader:loader){Standalone=true});return;}
        if(matches.Length==1){Manage(matches[0]);return;}
        var body=Dialog(LoaderName(loader)+"  "+version,750);
        body.Children.Add(Explain("Выбери сборку. У каждой свои моды и миры."));
        var list=List(body,285);
        foreach(var p in matches) list.Children.Add(Item(PackIcon(p),p.Name,Installed(p)?"Игра установлена":"Нужно установить игру","Открыть",()=>Manage(p)));
    }

    void NewInstance(string version,string loader)
    {
        var prefix=LoaderName(loader)+" "+version;
        var name=prefix;
        for(int i=2;cfg.Packs.Any(x=>!x.Standalone && x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));i++)name=prefix+" ("+i+")";
        Edit(new Pack(name,version,cfg.Folder,"",loader=="fabric",ModLoader:loader),separate:true);
    }

    Border VersionRow(string version,string date,string loader)
    {
        var choosing=route.PageId==12;
        var matches=choosing?Array.Empty<Pack>():Matches(version,loader);
        var ready=matches.Any(Installed);
        var row=new DockPanel();
        var actions=Line();
        var open=ActionButton(choosing?"Выбрать":matches.Length>1?"Выбрать":matches.Length==1?"Открыть":"Установить",
            ()=>{
                if(!choosing){OpenVersion(version,loader);return;}
                var kind=GameEngine.Supports(version,route.Platform)?route.Platform:"vanilla";
                Edit(new Pack(route.Kind,version,cfg.Folder,"",kind=="fabric",ModLoader:kind),separate:true);
            },matches.Length==0);
        open.Width=164;
        open.Padding=new Thickness(10,9,10,9);
        System.Windows.Automation.AutomationProperties.SetName(open,version+" · "+((TextBlock)open.Content).Text);
        if(matches.Length>0)
        {
            var extra=ActionButton("+",()=>NewInstance(version,loader));
            extra.ToolTip="Создать отдельную сборку с другими модами и мирами";
            System.Windows.Automation.AutomationProperties.SetName(extra,"Отдельная сборка "+version);
            actions.Children.Add(Gap(extra,0,0,8));
        }
        actions.Children.Add(open);
        DockPanel.SetDock(actions,Dock.Right);
        row.Children.Add(actions);
        if(matches.Length>0)
        {
            var status=Gap(Badge(matches.Length>1?"Установок  "+matches.Length:ready?"Установлена":"Не готова",ready),0,0,12);
            DockPanel.SetDock(status,Dock.Right);row.Children.Add(status);
        }
        row.Children.Add(Gap(Sprite(loader=="vanilla"?"grass":loader=="fabric"?"crystal":"chest",42),0,0,14));
        var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(Text(version,19,ink,true));
        title.Children.Add(Gap(Text((choosing?"Java Edition":LoaderName(loader))+"   /   "+date,14,muted),0,4));
        row.Children.Add(title);
        var card=Box(row,13);
        card.BorderThickness=new Thickness(4,0,0,0);
        card.BorderBrush=ready?Good:surface;
        return Gap(card,0,0,0,9);
    }

    void CatalogFor(string kind,Pack? pack=null)
    {
        var packId=pack?.Id??"";
        RecordRoute(new Route(2,packId,kind){MatchVersion=pack!=null});
        Go(2);
    }

    void PickCatalogPack(string category)
    {
        var body=Dialog("Выбери сборку",740);
        var list=List(body,280);
        foreach(var p in cfg.Packs.Where(p=>!p.Standalone).OrderByDescending(x=>x.Id==cfg.Active))
            list.Children.Add(Item(PackIcon(p),p.Name,Loader(p)+"  /  "+p.Version,p.Id==route.Id?"Выбрана":"Выбрать",()=>{
                CatalogFor(category,p);
            }));
        body.Children.Add(Gap(ActionButton("Создать сборку",()=>StartPack()),0,12));
    }

    void PackOptions(Pack p)
    {
        var body=Dialog("Управление сборкой",750);
        body.Children.Add(Gap(Type(p.Name,22),0,0,0,15));
        void Row(string title,string hint,Action run)
        {
            body.Children.Add(Item(PackIcon(p),title,hint,"Открыть",()=>{Dismiss();run();}));
        }
        Row("Настроить","Название и память Java",()=>Edit(p,cfg.Packs.IndexOf(p)));
        Row("Копии миров","Сохранить или восстановить миры",()=>Backups(p));
        Row("Диагностика","Проверка игры и журнал запуска",()=>Diagnostics(p));
        Row("Экспорт","Сохранить сборку в файл .mrpack",()=>ExportFile(p));
        Row("Ещё","Значок, обложка и инструменты модов",()=>PackTools(p));
        body.Children.Add(ActionButton("Убрать сборку",()=>RemoveProfile(p)));
    }

    Border PackTile(Pack p)
    {
        bool selected=p.Id==cfg.Active, ready=Installed(p);
        var stack=new StackPanel();
        var head=new DockPanel();
        var status=Badge(ready?"Готова":"Игра не скачана",ready);
        DockPanel.SetDock(status,Dock.Right);head.Children.Add(status);
        if(cfg.Covers.TryGetValue(p.Id,out var cover))head.Children.Add(Gap(CoverImage(cover,64),0,0,12));
        else
        {
            var tile=Box(Sprite(PackIcon(p),48),8);
            tile.Background=surface;
            head.Children.Add(Gap(tile,0,0,14));
        }
        var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var title=Text(p.Name,20,ink,true);title.ToolTip=p.Name;
        lines.Children.Add(title);

        int? mods=null;
        try
        {
            ValidateFolder(p);
            var folder=Path.Combine(p.Folder,"mods");
            PackArchive.PlainDirectory(folder);
            mods=Directory.Exists(folder)?Directory.EnumerateFiles(folder,"*.jar").Count():0;
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException){}
        var meta=Line(Badge(Loader(p),false),Gap(Text(p.Version,15,muted),10));
        lines.Children.Add(Gap(meta,0,7));
        head.Children.Add(lines);
        stack.Children.Add(head);
        var count=cfg.PlannedMods.GetValueOrDefault(p.Id)?.Count??0;
        var summary=Line(Mark("folder",muted,1),Gap(Text(p.Kind=="vanilla"?"Без загрузчика модов":"Модов  "+(mods?.ToString()??"—"),15,muted),9));
        if(count>0)summary.Children.Add(Gap(Text("К загрузке  "+count,15,Light?brandColor:accent),16));
        if(selected)summary.Children.Add(Gap(Line(Mark("check",Good,1),Gap(Text("На главной",15,Good),6)),18));
        stack.Children.Add(Gap(summary,0,12));
        var controls=Line(ActionButton("Открыть",()=>Manage(p),true),
            Gap(ActionButton(ready?"Играть":"Скачать игру",()=>RunGame(p,ready)),8));
        var select=ActionButton(selected?"Выбрана":"Выбрать",()=>{SelectPack(p);Go(3);});
        select.IsEnabled=!selected;
        select.ToolTip="Использовать на главной и в каталоге";
        controls.Children.Add(Gap(select,8));
        stack.Children.Add(Gap(controls,0,17));
        var card=Box(stack,14);
        card.BorderBrush=selected?accent:surface;
        card.BorderThickness=new Thickness(4,0,0,0);
        return card;
    }
}
