using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static async Task<List<string>> Differences(Pack p,PackArchive.Index spec,CancellationToken ct)
    {
        ValidateFolder(p);
        var errors=new List<string>();
        var dependencies=spec.dependencies;
        if(p.Version!=dependencies["minecraft"])errors.Add("Нужна версия Minecraft "+dependencies["minecraft"]);
        var key=dependencies.Keys.FirstOrDefault(k=>k!="minecraft");
        if((key=="fabric-loader"?"fabric":key??"vanilla")!=p.Kind)errors.Add("Нужен загрузчик "+(key??"Vanilla"));
        else if(key!=null)
        {
            string build=p.LoaderVersion;
            if(Installed(p))build=GameEngine.Pinned(p);
            if(build!=dependencies[key])errors.Add("Нужна сборка загрузчика "+dependencies[key]);
        }
        var actual=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var known=ContentFiles.Read(p.Folder);
        foreach(var folder in new[]{"mods","shaderpacks","resourcepacks"})
        {
            var dir=Path.Combine(p.Folder,folder);
            PackArchive.PlainDirectory(dir);
            if(!Directory.Exists(dir))continue;
            foreach(string path in Directory.EnumerateFiles(dir))
            {
                ct.ThrowIfCancellationRequested();
                if(!path.EndsWith(folder=="mods"?".jar":".zip",StringComparison.OrdinalIgnoreCase))continue;
                NoLink(path);
                var relative=folder+"/"+Path.GetFileName(path);
                if(PackArchive.NetworkHelper(relative))continue;
                using var input=File.OpenRead(path);
                actual[relative]=Convert.ToHexStringLower(await SHA512.HashDataAsync(input,ct));
            }
        }
        foreach(var file in spec.files)
        {
            if(actual.Remove(file.path,out string? digest))
            {
                if(digest!=file.Digest)errors.Add("Отличается   /   "+file.path);
                continue;
            }
            var same=actual.FirstOrDefault(x=>x.Value==file.Digest&&x.Key.Split('/')[0]==file.path.Split('/')[0]);
            if(same.Key!=null){actual.Remove(same.Key);continue;}
            var different=known.FirstOrDefault(x=>actual.ContainsKey(x.path)&&x.Project==file.Project);
            if(different!=null){actual.Remove(different.path);errors.Add("Другая версия   /   "+different.path+" → "+file.path);}
            else errors.Add("Нужен   /   "+file.path);
        }
        errors.AddRange(actual.Keys.Select(name=>"Только у тебя   /   "+name));
        return errors;
    }

    void SyncPanel(string payload,Action? ready=null)
    {
        var bytes=Convert.FromBase64String(payload);
        var spec=InspectShare(bytes);
        var digest=Convert.ToHexStringLower(SHA512.HashData(bytes));
        var body=Dialog("Сверка сборок   /   "+spec.dependencies["minecraft"],920);
        body.Children.Add(Explain(spec.name+"   /   "+spec.files.Length+" файлов Modrinth. Проверим содержимое модов, шейдеров и ресурспаков."));
        var status=Explain("Выбери свою сборку для проверки.");
        var list=List(body,255);
        body.Children.Add(Gap(status,0,10));
        var actions=Line();
        body.Children.Add(Gap(actions,0,14));
        var owner=popup;
        void Choose()
        {
            list.Children.Clear();actions.Children.Clear();
            foreach(var p in cfg.Packs.Where(p=>!p.Standalone).OrderByDescending(p=>p.Id==cfg.Active))
                list.Children.Add(Gap(ActionButton($"{p.Name}   /   {Loader(p)} {p.Version}",()=>Compare(p)),0,6));
            if(list.Children.Count==0)status.Text="Своих сборок пока нет. Можно установить отдельную копию.";
            actions.Children.Add(ActionButton("Состав и установка",()=>ShowSharedPack(payload)));
            actions.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
        }
        async void Compare(Pack p)
        {
            list.Children.Clear();actions.Children.Clear();
            status.Text="Сверяем файлы…";
            using var cancel=new CancellationTokenSource();
            void Stop(object sender,RoutedEventArgs e)=>cancel.Cancel();
            body.Unloaded+=Stop;
            try
            {
                var differences=await Task.Run(()=>Differences(p,spec,cancel.Token));
                if(owner!=popup)return;
                status.Text=differences.Count==0?"Версии и файлы совпадают. Настройки и сетевые моды проверяются отдельно.":"Различий   /   "+differences.Count;
                foreach(string diff in differences)list.Children.Add(Gap(Explain(diff,ink),0,7));
                if(differences.Count==0)
                {
                    list.Children.Add(Gap(Line(ItemArt(12,56),Gap(Type(p.Name,24),14)),0,25));
                    actions.Children.Add(ActionButton(ready==null?"Выбрать сборку":"Выбрать и готов",()=>{
                        if(!cfg.Packs.Contains(p))return;
                        SelectPack(p);Dismiss();ready?.Invoke();
                    },true));
                }
                else actions.Children.Add(ActionButton("Отдельная копия",()=>ShowSharedPack(payload,true),true));
            }
            catch(Exception e){if(owner==popup)status.Text=SafeMessage(e);}
            finally{body.Unloaded-=Stop;}
            if(owner!=popup)return;
            actions.Children.Add(Gap(ActionButton("Другие сборки",Choose),8));
            actions.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
        }
        Choose();
    }

    void PartyPanel(Func<Lobby?> currentLobby,Guid me,Action choose,Action launch,Action<Guid> sync,Action<bool> ready,Action reset)
    {
        var panel=Dialog("Лобби   /   Вместе",920);
        var title=Explain("");
        panel.Children.Add(title);
        var members=List(panel,218);
        var info=Explain("");
        panel.Children.Add(Gap(info,0,10));
        var actions=Line();
        panel.Children.Add(Gap(actions,0,14));
        var owner=popup;
        Lobby? previous=null;
        static (Guid,string,string,bool) VisibleMember(Member m)=>(m.id,m.name,m.role,m.ready);
        void Render()
        {
            if(popup!=owner)return;
            var lobby=currentLobby();
            if(lobby==null){Dismiss();return;}
            if(previous!=null&&previous.epoch==lobby.epoch&&previous.role==lobby.role&&previous.pin==lobby.pin
                &&previous.members.Select(VisibleMember).SequenceEqual(lobby.members.Select(VisibleMember))
                &&previous.posts.FirstOrDefault(x=>x.id==previous.pin)==lobby.posts.FirstOrDefault(x=>x.id==lobby.pin))return;
            previous=lobby;
            var players=lobby.members.Where(m=>m.role!="invite").OrderByDescending(m=>m.ready).ToList();
            var own=players.FirstOrDefault(x=>x.id==me);
            var pack=lobby.posts.FirstOrDefault(p=>p.id==lobby.pin&&p.shared);
            int count=players.Count(x=>x.ready);
            title.Text=$"Раунд {lobby.epoch}   /   Готовы {count} из {players.Count}";
            members.Children.Clear();
            foreach(var member in players)
            {
                var row=new DockPanel();
                var status=Text(member.ready?"Готов":"Ожидание",16,member.ready?brandColor:muted);
                DockPanel.SetDock(status,Dock.Right);
                row.Children.Add(status);
                row.Children.Add(Text(member.name+(member.id==me?"   ·   ты":"")+(member.role=="owner"?"   ·   хозяин":""),16,ink));
                members.Children.Add(Gap(Box(row,10),0,5,12));
            }
            info.Text=pack!=null?(pack.body.Length>100?pack.body[..100]+"…":pack.body):"Организатор может выбрать сборку из библиотеки группы. Готовность без сверки отмечается вручную.";
            actions.Children.Clear();
            if(own==null)return;
            actions.Children.Add(ActionButton(own.ready?"Не готов":"Я готов",()=>ready(!own.ready),!own.ready));
            if(pack!=null)actions.Children.Add(Gap(ActionButton("Сверить",()=>sync(pack.id)),7));
            if(lobby.role is "owner" or "admin")
            {
                actions.Children.Add(Gap(ActionButton("Сборка раунда",choose),7));
                actions.Children.Add(Gap(ActionButton("Сбросить",reset),7));
            }
            actions.Children.Add(Gap(ActionButton("Играть",launch,count==players.Count),7));
            actions.Children.Add(Gap(ActionButton("Закрыть",Dismiss),7));
        }
        var tick=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        tick.Tick+=(_,_)=>Render();
        panel.Unloaded+=(_,_)=>tick.Stop();
        Render();if(owner==popup)tick.Start();
    }
}