using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

internal sealed record Invite(string Host,int Port,string Version,bool Steam=false)
{
    internal bool AllowRelay {get;init;}
    internal string? DirectSecret {get;init;}
    internal Guid DirectBond {get;init;}
    internal string Address=>Host+":"+Port;
    internal static Invite Parse(string addr,string version)
    {
        var parts=addr.Trim().Split(':');
        var host=parts[0].ToLowerInvariant();
        int port=25565;
        if(parts.Length>2||host.Length>253||!host.Contains('.')||
           !host.Split('.').All(x=>Regex.IsMatch(x,@"\A[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\z"))||
           parts.Length==2&&(!int.TryParse(parts[1],out port)||port is <1 or >65535)||
           !Regex.IsMatch(version,@"\A[0-9A-Za-z._-]{1,65}\z"))
            throw new IOException("Проверь адрес сервера и порт.");
        return new(host,port,version);
    }
}
public partial class MainWindow
{
    sealed record Attachment(string attachment);
    void InviteFriend(Action<string,string,string> send,string friend="Друг")
    {
        var pack=cfg.Packs.FirstOrDefault(x=>x.Id==playingPack)??ActivePack;
        if(pack==null){Notice("Приглашение","Выбери сборку или версию игры.");return;}
        var d=Dialog("Пригласить в игру   /   "+friend,750);
        d.Children.Add(Gap(ActionButton("Проверить сеть / NAT",DirectInfo),0,0,0,6));
        if(running&&social is {} directApi){
            var bond=selectedFriend;
            d.Children.Add(Gap(ActionButton("Напрямую",()=>DirectOffer(directApi,bond,friend),true),0,0,0,8));
        }
        if(!running)d.Children.Add(Gap(ActionButton("Создать мир для друга",()=>Together(pack),true),0,0,0,8));
        if(HasSteam(pack)&&running)d.Children.Add(Gap(ActionButton("Мой мир через Steam",()=>SteamHost(pack),true),0,0,0,12));
        d.Children.Add(Gap(ActionButton("Через e4mc",()=>PrepareWorld(pack,friend,send),true),0,0,0,12));
        d.Children.Add(Explain("Minecraft "+pack.Version+"   /   "+Loader(pack)+"\n\nАдрес готового сервера можно отправить ниже. Он сохранится в чате."));
        d.Children.Add(Gap(Text("Домен e4mc или адрес сервера"),0,15));
        var input=Field("","Сервер");input.MaxLength=260;
        d.Children.Add(Gap(input,0,8));
        d.Children.Add(Gap(Line(ActionButton("Вставить адрес",()=>{
            try{var value=Clipboard.GetText().Trim();input.Text=Invite.Parse(value,pack.Version).Address;}
            catch{Notify("Адрес","Скопируй только домен или адрес с портом.");}
        }),Gap(ActionButton("Как открыть мир",()=>InternetWorld(pack)),8)),0,10));
        var error=Explain("",accent);d.Children.Add(Gap(error,0,8));
        d.Children.Add(Gap(Line(ActionButton("Пригласить",()=>{
            try{
                var val=Invite.Parse(input.Text,pack.Version);
                send("Игра   /   "+val.Version+"   /   "+Loader(pack),"join",val.Address+"\n"+val.Version);
            }catch(IOException e){error.Text=e.Message;}
        },true),Gap(ActionButton("Отмена",Dismiss),8)),0,15));
    }
    void JoinDialog(string payload,bool acceptSteam=false){
        var parts=payload.Split('\n');
        var kind=SteamKind(parts);
        bool steam=kind.Length>0;
        var invite=Invite.Parse(parts[0],parts[1]) with {Steam=steam};
        bool Match(Pack p)=>p.Version==invite.Version&&(!steam||p.Kind==kind);
        if(steam&&acceptSteam&&cfg.Packs.Where(Match).ToArray() is [var single]){
            try{CheckSteamPack(single);}
            catch(IOException ex){Notice("Steam P2P",ex.Message);return;}
            JoinAfterExit(single,invite);
            return;
        }
        var d=Dialog("Подключиться к игре?");
        d.Children.Add(Text(invite.Address,24,accent));
        d.Children.Add(Gap(Explain(steam?"Steam P2P · "+kind+" "+invite.Version+". Запусти Steam. При принятии установим мод с Modrinth и подключимся после запуска. Принимай только приглашения знакомых.":"Minecraft "+invite.Version+". При соединении сервер увидит твой IP. Подключайся только к знакомым серверам. Если игра запущена, сохрани мир и выйди после принятия."),0,14));
        var list=List(d,164);
        foreach(var p in cfg.Packs.Where(Match)){
            list.Children.Add(Gap(ActionButton((steam?"Принять   /   ":"Играть   /   ")+p.Name+"   /   "+Loader(p),()=>{
                JoinAfterExit(p,invite);
            },true),0,8));
        }
        if(steam&&list.Children.Count==0)list.Children.Add(ActionButton("Создать сборку и подключиться",()=>{
            try{
                if(!SteamOpen())throw new IOException("Сначала запусти Steam.");
                var selected=invite.Version=="1.12.2"?CreatePairWorld():NewDirectPack(invite.Version,kind);
                JoinAfterExit(selected,invite);
            }catch(Exception e){Notice("Steam P2P",SafeMessage(e));}
        },true));
        if(list.Children.Count==0)list.Children.Add(Gap(Explain("Сначала установи эту версию или сборку друга."),0,14));
        d.Children.Add(Line(ActionButton("Скопировать адрес",()=>{
            try{Clipboard.SetText(invite.Address);Dismiss();Notify("Адрес скопирован",invite.Address);}
            catch{Notify("Адрес сервера",invite.Address);}
        }),Gap(ActionButton("Назад",Dismiss),8)));
    }
    static async Task<string> Manifest(Pack p){
        var file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".mrpack");
        try{
            if(!Directory.Exists(p.Folder))throw new IOException("Сначала установи сборку.");
            await PackArchive.Export(p,file,CancellationToken.None);
            if(new FileInfo(file).Length>393216)throw new IOException("Описание сборки слишком большое для чата.");
            return Convert.ToBase64String(await File.ReadAllBytesAsync(file));
        }finally{File.Delete(file);}
    }
    static PackArchive.Index InspectShare(byte[] data){
        using var archive=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read);
        if(archive.Entries.Count!=1||archive.Entries[0].FullName!="modrinth.index.json"||archive.Entries[0].Length>2097152)throw new IOException("Некорректное описание сборки.");
        using var file=archive.Entries[0].Open();
        var index=JsonSerializer.Deserialize<PackArchive.Index>(file);
        if(index is not {files.Length:<=2000,dependencies:not null,name.Length:>0 and <=64}||!index.dependencies.ContainsKey("minecraft")||
           index.dependencies.Count>2||index.dependencies.Any(x=>!Regex.IsMatch(x.Value,@"\A[A-Za-z0-9_.+-]{1,90}\z")||x.Key is not ("minecraft" or "fabric-loader" or "forge" or "neoforge"))||
           index.files.Any(x=>x.Source==""||!Regex.IsMatch(x.path,@"\A(mods/[^/\\]+\.jar|(resourcepacks|shaderpacks)/[^/\\]+\.zip)\z",RegexOptions.IgnoreCase)||x.fileSize is <1 or >ContentFiles.Max))
            throw new IOException("Сборка содержит неподдерживаемые файлы.");
        return index;
    }
    static string InviteCaption(string body,bool own)
    {
        if(own)return body.StartsWith("Напрямую",StringComparison.Ordinal)?"Связь":"Скопировать адрес";
        return body.StartsWith("Steam P2P   /   ",StringComparison.Ordinal)?SteamAccept:"Принять";
    }

    async Task AttachmentDialog(Social api,Social.Letter letter){
        var page=generation;var peer=selectedFriend;
        var payload=(await api.Read<Attachment>("letters?select=attachment&id=eq."+letter.id)).Single().attachment;
        if(page!=generation||peer!=selectedFriend)return;
        if(letter.kind=="join"&&letter.author==api.Me)
        {
            if(payload.StartsWith(DirectPrefix+"\n",StringComparison.Ordinal)){DirectInfo();return;}
            var parts=payload.Split('\n');
            if(parts.Length<2)throw new IOException("Адрес недоступен.");
            Clipboard.SetText(Invite.Parse(parts[0],parts[1]).Address);
            Toast("Сетевая игра","Адрес скопирован");
            return;
        }
        if(letter.kind=="join"&&payload.StartsWith(DirectPrefix+"\n")){DirectAccept(payload,letter,peer);return;}
        if(letter.kind=="join"){JoinDialog(payload,letter.body.StartsWith("Steam P2P   /   ",StringComparison.Ordinal)&&letter.author!=api.Me);return;}
        if(letter.kind=="photo"&&letter.body==VoiceTitle&&payload.StartsWith(VoicePrefix,StringComparison.Ordinal))
        {
            var samples=Convert.FromBase64String(payload[VoicePrefix.Length..]);
            if(samples.Length is <1600 or >MaxVoice)throw new IOException("Неверная запись.");
            VoicePanel("Чат",null,samples);return;
        }
        if(letter.kind=="photo"){ShowShot(Convert.FromBase64String(payload));return;}
        if(letter.kind=="gift"){ReceiveGift(payload,letter.author==api.Me);return;}
        ShowSharedPack(payload);
    }
    void ShowSharedPack(string payload,bool copy=false){
        var bytes=Convert.FromBase64String(payload);
        var spec=InspectShare(bytes);
        var digest=Convert.ToHexStringLower(System.Security.Cryptography.SHA512.HashData(bytes));
        var d=Dialog("Сборка друга",760);
        d.Children.Add(Text(spec.name,24));
        d.Children.Add(Gap(Explain(string.Join("   /   ",spec.dependencies.Select(x=>x.Key+" "+x.Value))+
            $"\nФайлов из Modrinth   {spec.files.Length}   /   {spec.files.Sum(x=>x.fileSize)/1048576d:0.0} МБ без игры",accent),0,12));
        CompareFiles(d,spec);
        d.Children.Add(Gap(Explain("Установим игру и дополнения в отдельную сборку. Моды выполняют код на компьютере. Проверь список и доверяй только знакомым авторам. Миры, настройки и сторонние файлы не передаются."),0,10));
        var existing=copy?null:cfg.Packs.FirstOrDefault(p=>p.ArchiveDigest==digest&&Directory.Exists(p.Folder));
        d.Children.Add(Gap(Line(existing!=null?ActionButton("Открыть сборку",()=>{Dismiss();Manage(existing);},true):
            ActionButton(copy?"Скачать копию":"Скачать",()=>InstallShare(bytes,digest,copy),true),Gap(ActionButton("Сверить",()=>SyncPanel(payload)),8),Gap(ActionButton("Назад",Dismiss),10)),0,14));
    }
    void CompareFiles(StackPanel d,PackArchive.Index spec){
        var local=ActivePack;
        var known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        if(local!=null){
            try{
                ValidateFolder(local);
                foreach(var f in ContentFiles.Read(local.Folder)){
                    var path=System.IO.Path.Combine(local.Folder,f.path);
                    if(File.Exists(path)&&new FileInfo(path).Length==f.fileSize)known[f.path]=f.Digest;
                }
            }catch(IOException){known.Clear();}
        }
        bool Match(ContentFile f)=>known.TryGetValue(f.path,out var digest)&&digest!=""&&digest==f.Digest;
        if(local!=null)d.Children.Add(Gap(Explain("По каталогу «"+local.Name+"» совпадает "+spec.files.Count(Match)+" из "+spec.files.Length+". Для новой сборки проверим файлы при установке.",accent),0,8));
        var list=List(d,128);
        foreach(var f in spec.files.OrderBy(Match))list.Children.Add(Gap(Text((Match(f)?"✓  ":known.ContainsKey(f.path)?"Другая версия  /  ":"+  ")+f.path),0,4));
    }
    void InstallShare(byte[] bytes,string digest,bool copy=false){
        if(Busy||running){Notice("Сборки","Закрой игру и дождись других загрузок.");return;}
        var root=cfg.Folder;
        Work("Сборка друга",async (progress,ct)=>{
            if(Official(root))throw new IOException("Выбери отдельную папку 8to1.");
            if(!copy&&cfg.Packs.Any(p=>p.ArchiveDigest==digest&&Directory.Exists(p.Folder)))return "Уже установлена.";
            var file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".mrpack");
            try{
                await File.WriteAllBytesAsync(file,bytes,ct);
                using var guard=File.OpenRead(file);
                if(Convert.ToHexStringLower(await System.Security.Cryptography.SHA512.HashDataAsync(guard,ct))!=digest)throw new IOException("Описание изменилось.");
                var result=await Task.Run(()=>PackArchive.Import(file,root,progress,ct),ct);
                var name=result.Pack.Name;
                for(int i=2;cfg.Packs.Any(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));i++)name=result.Pack.Name+" ("+i+")";
                var p=result.Pack with{Name=name,ArchiveDigest=digest};
                cfg.Packs.Add(p);cfg.Projects[p.Id]=result.Projects;SelectPack(p);Save();
                await GameEngine.InstallAsync(Library(p),p,progress,ct);
                return "Готово   /   "+name;
            }finally{File.Delete(file);}
        });
    }
}