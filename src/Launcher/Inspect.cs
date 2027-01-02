#if INSPECT
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Automation;
using System.Text.Json;
namespace LauncherLab;
public partial class MainWindow
{
    async Task Examine(){
        var output=AppContext.BaseDirectory;
        string log=System.IO.Path.Combine(output,"qa.log");
        File.WriteAllText(log,"Start\n");
        void Log(string text)=>File.AppendAllText(log,text+"\n");
        async Task Shot(string name){
            await Task.Delay(260);Root.UpdateLayout();
            var img=new RenderTargetBitmap(1152,648,96,96,PixelFormats.Pbgra32);
            img.Render(Root);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
            using var f=File.Create(System.IO.Path.Combine(output,name+".png"));enc.Save(f);Log(name);
        }
        static IEnumerable<T> Elements<T>(DependencyObject root) where T:DependencyObject{
            if(root is T element)yield return element;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                foreach(var c in Elements<T>(VisualTreeHelper.GetChild(root,i)))yield return c;
        }
        Button? Locate(string label)=>Elements<Button>(popup??Root).FirstOrDefault(b=>AutomationProperties.GetName(b)==label);
        void Click(string label){
            Root.UpdateLayout();
            var b=Locate(label)??throw new Exception("Missing button "+label);
            if(!b.IsEnabled)throw new Exception("Disabled: "+label);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        async Task Until(Func<bool> ok,int seconds=40){
            for(int i=0;i<seconds*10;i++){Root.UpdateLayout();if(ok())return;await Task.Delay(100);}
            throw new Exception("Timeout");
        }
        try{
            if(Environment.GetCommandLineArgs().Contains("--layout-review")){
                var issues = new HashSet<string>();
                async Task Review(string title, bool capture=true){
                    await Task.Delay(45);
                    Root.UpdateLayout();
                    foreach(var node in Elements<FrameworkElement>(popup??Root)){
                        if(!node.IsVisible || node.ActualWidth==0 || node.ActualHeight==0)continue;
                        var pos=node.TranslatePoint(new Point(),Root);
                        if(pos.Y<0 || pos.Y>=648)continue;
                        var clip=System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(node);
                        if(clip!=null && clip.Bounds.Width+1<node.ActualWidth && node is not ScrollViewer){
                            var hint=Elements<TextBlock>(node).FirstOrDefault()?.Text;
                            if(hint!=null)issues.Add($"{title} clip {node.GetType().Name} {pos.X:F0},{pos.Y:F0} {node.ActualWidth:F0}>{clip.Bounds.Width:F0} {hint}");
                        }
                        if(node is Button btn && (pos.X < -1 || pos.X+btn.ActualWidth>1153))
                            issues.Add($"{title} outside {AutomationProperties.GetName(btn)}");
                        if(node is not TextBlock t||t.Text==""||t.TextWrapping!=TextWrapping.NoWrap)continue;
                        var copy=new TextBlock{Text=t.Text,FontFamily=t.FontFamily,FontSize=t.FontSize,FontWeight=t.FontWeight};
                        copy.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                        if(copy.DesiredSize.Width>t.ActualWidth+2)
                            issues.Add($"{title} trim {pos.X:F0},{pos.Y:F0} {copy.DesiredSize.Width:F0}>{t.ActualWidth:F0} {t.Text}");
                    }
                    File.WriteAllLines(Path.Combine(output,"issues.txt"),issues);
                    if(capture)await Shot(title);
                }
                cfg=new Pref{Theme=1,Folder=Path.Combine(output,"layout-test"),Nickname="FoxTest123456789",Lite=true,Season="Зима",Weather="Снег",Sky="Ночь"};
                Directory.CreateDirectory(cfg.Folder);
                Go(0);await Review("empty");
                var layoutId=Guid.NewGuid().ToString("N");
                var demo=new Pack("Выживание с друзьями","1.21.1",Instance(cfg.Folder,layoutId),"",true,layoutId,"fabric","0.16.14");
                Directory.CreateDirectory(demo.Folder);cfg.Packs.Add(demo);SelectPack(demo);
                Go(0);await Review("main");
                var hero=Elements<Button>(Root).First(b=>b.Tag is "hero");
                hero.Content=Line(Mark("play", onAccent), Gap(Type("Играть", 24, onAccent), 16));
                var glow=(Border)hero.Template.FindName("Glow",hero);
                glow.BorderBrush=(Brush)FindResource("Highlight");glow.BorderThickness=new Thickness(2);
                glow.Background=C("19FFFFFF");await Review("hover");
                Click("Свернуть меню");await Review("compact");Click("Развернуть меню");
                Click("Играть с другом");await Review("coop");Dismiss();
                Click("Домик");Click("Облик");await Review("house");
                Click("Интерьер");await Review("interior");Click("Находки");await Review("finds");Click("Готово");
                Go(4);await Review("settings");
                foreach(var (label,testId) in new[]{("Профиль","profile"),("Пейзаж","weather"),("Свои звуки","sounds"),("О 8to1","about"),("Обновления","updates")}){
                    Click(label);await Review(testId);Dismiss();
                }
                WorldOptions();Click("День");Click("Лето");Click("Ясно");Click("Готово");Go(0);await Review("day");
                WorldOptions();Click("Ночь");Click("Зима");Click("Готово");
                Go(13);await Review("friends");Click("Вход");await Review("login");
                Go(8);await Review("skin");if(Locate("Библиотека")!=null){Click("Библиотека");await Review("gallery");Click("Закрыть");}
                Click("Ely.by");await Review("ely");Click("Отмена");Click("В игру");await Review("skinTarget");Dismiss();
                Go(3);await Review("packs");Click("Архив");await Review("archive");Click("Закрыть");Manage(demo);await Review("pack");
                foreach(var category in new[]{"Шейдеры","Ресурспаки","Датапаки","Моды"}){
                    Click(category);await Review("pack-"+category);
                }
                PackTools(demo);await Review("extra");Dismiss();
                Diagnostics(demo);await Review("diagnostics");Dismiss();
                Backups(demo);await Review("backup");Dismiss();
                PackOptions(demo);await Review("tools");Dismiss();
                Performance(demo);await Task.Delay(1500);await Review("boost");Dismiss();
                Edit(demo,0);await Review("editor");StartPack("Новая сборка");await Review("intro");
                Click("Далее  /  Версия игры");await Task.Delay(1100);await Review("pick");
                Go(1);await Task.Delay(900);await Review("versions");
                foreach(var filterName in new[]{"Бета","Альфа","Снапшоты","Релизы","Forge","NeoForge","Fabric"}){
                    if(Locate(filterName) is {IsEnabled:true}){Click(filterName);await Review("filter-"+filterName);}
                }
                Go(2);await Task.Delay(1800);await Review("catalog");
                foreach(var (label,testId) in new[]{("Датапаки","data"),("Шейдеры","shaders"),("Ресурспаки","resources"),("Готовые сборки","modpacks")}){
                    if(Locate(label)==null){Log("Missing "+label);continue;}
                    Click(label);await Task.Delay(1300);await Review(testId);
                }
                Go(5);
                cfg.Resume.Add(new(demo.Id,"mod","Тестовая загрузка"));Go(5);
                Click("Тестовая загрузка · Продолжить");await Review("resume");Click("Закрыть");cfg.Resume.Clear();
                Work("Проверка очереди",async (pr,ct)=>{pr.Report(("Проверка отмены",75));await Task.Delay(15000,ct);return "";});
                Work("Следующая задача",(_,_)=>Task.FromResult("Готово"));
                await Review("queue");Click("Отменить");await Until(()=>!Busy);
                if(finished[0].State!="Готово"||finished[1].State!="Отменено")throw new Exception("queue");
                await Review("done");finished.Clear();
                Notify("Не удалось проверить сборку","Проверка размеров",true);Go(5);await Review("downloads");Go(6);await Review("favorites");Go(7);await Review("stats");
                Step(false);if(current!=6)throw new Exception("back");Step(true);if(current!=7)throw new Exception("forward");
                for(int ix=0;ix<themes.Length;ix++)foreach(bool carved in new[]{true,false}){
                    Go(4);Click(themes[ix].Split()[0]);Click(carved?"Резные панели":"Классика");
                    var stored=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!;
                    if(stored.Theme!=ix||stored.Carved!=carved)throw new Exception("settings persistence");
                    cfg.Weather="Ясно";
                    foreach(int testId in new[]{0,3,4,5,6,7,8,11,13}){
                        Go(testId);await Review($"theme{ix}-{carved}-{testId}",testId==0||testId==4);
                    }
                }
                Log("PASS layout");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--coop110")){
                var key=Guid.NewGuid().ToString("N");var p110=new Pack("Дом","1.12.2",Instance(output,key),"",false,key,"forge");
                Directory.CreateDirectory(p110.Folder);cfg.Packs.Add(p110);SelectPack(p110);Go(0);await Shot("home110");Click("Играть с другом");await Shot("modes110");Click("Я создаю мир");await Until(()=>LanSupport.Check(p110.Folder));Dismiss();
                await LanSupport.Install(p110.Folder,default);
                await LanSupport.Install(p110.Folder,default);
                if(!LanSupport.Check(p110.Folder)||Directory.GetFiles(Path.Combine(p110.Folder,"mods")).Length!=1)throw new Exception("Install");
                var dummy=Path.Combine(p110.Folder,"mods","e4mc-check.jar");File.WriteAllText(dummy,"test");
                try{LanSupport.Check(p110.Folder);throw new Exception("Missed conflict");}catch(IOException){Log("Conflict PASS");}
                Log("Install PASS");
                cfg.Packs.Clear();cfg.Folder=output;
                if(SuggestedWorld()!=null)throw new Exception("Stale profile");
                var guest110=CreatePairWorld();
                if(SuggestedWorld()!=guest110)throw new Exception("Selection");
                await LanSupport.Install(guest110.Folder,default);
                if(!LanSupport.Check(guest110.Folder)||guest110.Folder==p110.Folder)throw new Exception("Guest install");
                Log("Guest PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--live102")){
                var key102=Guid.NewGuid().ToString("N");var dir102=Path.Combine(output,"live102");
                cfg=new Pref{Folder=dir102,Nickname="QA_Test",Lite=true,ShareActivity=true};
                social?.Dispose();social=new Social(Social.Production,dir102);
                var a=social;
                using var b=new Social(Social.Production,Path.Combine(dir102,"b"));
                if(!a.Registered)await a.SignIn("qa"+key102[..10],Guid.NewGuid()+"!Z1",true);
                Log(a.Me.ToString());
                if(b.Me==Guid.Empty)await b.Guest();Log(b.Me.ToString());
                foreach(var oldBond in await a.Read<Social.Bond>("bonds"))if(oldBond.sender==b.Me||oldBond.recipient==b.Me)await a.Change("bonds?id=eq."+oldBond.id,null,System.Net.Http.HttpMethod.Delete);
                cfg.SocialEnabled=true;Go(13);
                await Until(()=>Elements<TextBlock>(Page).Any(x=>x.Text.StartsWith("Друзья   0")),12);
                await b.Change("bonds",new{recipient=a.Me});
                await Until(()=>Locate("Принять")!=null,10);Log("incoming live PASS");
                Click("Принять");await Until(()=>Locate("Отправить")!=null,10);
                var pair102=(await b.Read<Social.Bond>("bonds")).Single();
                await b.Ping("В игре b1.7.3");
                await Until(()=>Elements<TextBlock>(Page).Any(x=>x.Text=="В игре b1.7.3"),10);
                playingVersion="b1.7.3";await Heartbeat();
                if(!(await b.Snapshot(pair102.id)).online.Any(x=>x.player==a.Me&&x.activity=="В игре b1.7.3"))throw new Exception("beta");
                await b.Hide();await Until(()=>Elements<TextBlock>(Page).Any(x=>x.Text=="Не в сети"),10);Log("presence PASS");
                await b.Change("letters",new{bond=pair102.id,body="Игра",kind="join",attachment="play.example.org:25565\n1.20.1"});
                await Until(()=>Locate("Подключиться")!=null,10);await Shot("live");Click("Подключиться");await Until(()=>Locate("Скопировать адрес")!=null);Click("Назад");
                var share102=new Pack("Пример","1.20.1",Path.Combine(dir102,"source"),"",true,"demo","fabric","0.16.14");
                Directory.CreateDirectory(Path.Combine(share102.Folder,"mods"));
                byte[] sample="QA metadata only"u8.ToArray();
                var mod102=new ContentFile("mods/test.jar",new(){{"sha512",Convert.ToHexStringLower(System.Security.Cryptography.SHA512.HashData(sample))}},["https://cdn.modrinth.com/data/TESTTEST/versions/TESTTEST/test.jar"],sample.Length);
                File.WriteAllBytes(Path.Combine(share102.Folder,mod102.path),sample);
                ContentFiles.Record(share102.Folder,[mod102]);
                var encoded=await Manifest(share102);Log("manifest "+encoded.Length);
                await b.Change("letters",new{bond=pair102.id,body="Сборка",kind="pack",attachment=encoded});
                await Until(()=>Locate("Открыть сборку")!=null,12);Click("Открыть сборку");
                await Until(()=>Locate("Скачать")!=null,12);await Shot("download");
                Dismiss();
                await a.Change("bonds?id=eq."+pair102.id,null,System.Net.Http.HttpMethod.Delete);
                await Until(()=>Locate("Отправить")==null,10);
                var peerCode=(await b.Read<Social.Player>("players")).Single().friend_code;
                Click("+ Добавить");Elements<TextBox>(popup!).Single().Text=peerCode;Click("Отправить заявку");
                await Until(()=>Locate("Отменить заявку")!=null,10);
                var outgoing=(await b.Read<Social.Bond>("bonds")).Single();
                await b.Change("bonds?id=eq."+outgoing.id,new{accepted=true},System.Net.Http.HttpMethod.Patch);
                await Until(()=>Locate("Отправить")!=null,10);
                Click("Сборка");Click("Назад");
                await a.Change("bonds?id=eq."+outgoing.id,null,System.Net.Http.HttpMethod.Delete);
                Log("outgoing live PASS");
                if(encoded!=await Manifest(share102))throw new Exception("unstable archive");
                var cacheDir=Path.Combine(dir102,".8to1-downloads");Directory.CreateDirectory(cacheDir);
                File.WriteAllBytes(Path.Combine(cacheDir,mod102.Digest+".part"),sample);
                var parcel=Path.Combine(dir102,"incoming.mrpack");
                File.WriteAllBytes(parcel,Convert.FromBase64String(encoded));
                var received=await PackArchive.Import(parcel,dir102,new Progress<(string Text,double Percent)>(),default);
                if(received.Pack.LoaderVersion!="0.16.14"||!File.ReadAllBytes(Path.Combine(received.Pack.Folder,mod102.path)).SequenceEqual(sample))throw new Exception("pack mismatch");
                Log("cached import PASS");
                await ClearPresence();Log("PASS live");return;
            }

            if(Environment.GetCommandLineArgs().Contains("--group120")){
                using var owner120=new Social(Social.Production,Path.Combine(output,"first120"));
                using var guest120=new Social(Social.Production,Path.Combine(output,"second120"));
                if(owner120.Me==Guid.Empty)await owner120.Guest();
                if(guest120.Me==Guid.Empty)await guest120.Guest();
                Log(owner120.Me.ToString());Log(guest120.Me.ToString());
                await owner120.Change("bonds",new{recipient=guest120.Me});
                var pair120=(await guest120.Read<Social.Bond>("bonds")).Single(x=>x.sender==owner120.Me);
                var url120="bonds?id=eq."+pair120.id;
                var r=(await owner120.Change("rpc/groups12",new{op="create",v="Лисья нора",extra="crystal"})).GetGuid();
                try{
                    await guest120.Change(url120,new{accepted=true},System.Net.Http.HttpMethod.Patch);
                    await owner120.Change("rpc/groups12",new{op="invite",r,t=guest120.Me});
                    await guest120.Change("rpc/groups12",new{op="accept",r});
                    await guest120.Change("rpc/groups12",new{op="send",r,v="Кто сегодня строит дом?"});
                    await guest120.Change("rpc/groups12",new{op="ready",r,v="yes"});
                    social=owner120;current=13;generation++;Dismiss();Page.Children.Clear();GroupPage(owner120);
                    await Until(()=>Elements<TextBlock>(Root).Any(x=>x.Text=="Кто сегодня строит дом?"),8);
                    Click("Я готов");
                    await Until(()=>Elements<TextBlock>(Root).Any(x=>x.Text=="Все готовы!"),8);
                                        await Shot("group120");
                    var pack120=new Pack("Лес","1.12.2",Path.Combine(output,"plain120"),"",false,"demo","vanilla");
                    Directory.CreateDirectory(pack120.Folder);
                    var base120=await Manifest(pack120);
                    await guest120.Change("rpc/groups12",new{op="send",r,v="Лес",extra=base120});
                    var library120=await owner120.Change("rpc/group_library12",new{r});
                    var shared120=(await owner120.Change("rpc/groups12",new{op="download",r,t=library120[0].GetProperty("id").GetGuid()})).GetString();
                    if(InspectShare(Convert.FromBase64String(shared120!)).name!="Лес")throw new Exception("Share failed");
                    await guest120.Change("letters",new{bond=pair120.id,kind="gift",body="Подарок",attachment="2"});
                    if((await owner120.Read<Social.Letter>("letters?bond=eq."+pair120.id)).Length!=1)throw new Exception("Gift");
                    Log("PASS GIFT");
                    var sound150=VoicePrefix+Convert.ToBase64String(Enumerable.Repeat((byte)128,MaxVoice).ToArray());
                    await guest120.Change("letters",new{bond=pair120.id,kind="photo",body=VoiceTitle,attachment=sound150});
                    var echo150=await owner120.Read<Attachment>("letters?select=attachment&kind=eq.photo&bond=eq."+pair120.id);
                    if(echo150.Single().attachment!=sound150)throw new Exception("Media");
                    Log("PASS voice envelope");
                    var post150=library120[0].GetProperty("id").GetGuid();
                    await owner120.Change("rpc/groups12",new{op="reset",r});
                    await owner120.Change("rpc/groups12",new{op="pin",r,t=post150});
                    var round150=(await guest120.Change("rpc/groups12",new{op="view",r})).Deserialize<Lobby>()!;
                    if(round150.pin!=post150||round150.members.Any(m=>m.ready))throw new Exception("round");
                    Log("PASS lobby");
                    Log("PASS GROUP PACK");Click("Участники");await Shot("members120");Log("PASS");
                }finally{
                    await owner120.Change("rpc/groups12",new{op="delete",r});
                    await owner120.Change(url120,null,System.Net.Http.HttpMethod.Delete);
                }
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--overlay108")){
                cfg=new Pref{Folder=Path.Combine(output,"qa108"),Nickname="QA108",Lite=true};Go(0);
                using var first108=new Social(Social.Production,Path.Combine(output,"first108"));
                using var other108=new Social(Social.Production,Path.Combine(output,"other108"));
                if(first108.Me==Guid.Empty)await first108.Guest();
                if(other108.Me==Guid.Empty)await other108.Guest();
                Log(first108.Me.ToString());Log(other108.Me.ToString());
                foreach(var old108 in await first108.Read<Social.Bond>("bonds"))if(old108.recipient==other108.Me)await first108.Change("bonds?id=eq."+old108.id,null,System.Net.Http.HttpMethod.Delete);
                await first108.Change("bonds",new{recipient=other108.Me});
                var pair108=(await other108.Read<Social.Bond>("bonds")).Single(x=>x.sender==first108.Me);
                var url108="bonds?id=eq."+pair108.id;
                try{
                    await other108.Change(url108,new{accepted=true},System.Net.Http.HttpMethod.Patch);
                    await other108.Ping("В игре 1.20.1");
                    await other108.Change("letters",new{bond=pair108.id,body="Идём в шахту?"});
                    ShowChat(first108);
                    await Until(()=>Elements<TextBlock>(chatWindow!).Any(x=>x.Text=="Идём в шахту?"),15);
                    var box108=Elements<TextBox>(chatWindow!).Single();box108.Text="Да, беру факелы!";
                    Elements<Button>(chatWindow!).Single(x=>AutomationProperties.GetName(x)=="Отправить").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await Until(()=>Elements<TextBlock>(chatWindow!).Any(x=>x.Text=="Да, беру факелы!"),15);
                    if((await other108.Read<Social.Letter>("letters?bond=eq."+pair108.id)).Length!=2)throw new Exception("send");
                    await other108.Change("letters",new{bond=pair108.id,body="Мой мир   /   1.20.1",kind="join",attachment="play.example.org:25565\n1.20.1"});
                    refreshChat?.Invoke();await Until(()=>Elements<TextBlock>(chatWindow!).Any(x=>x.Text=="Скопировать адрес"),12);
                    await Task.Delay(250);
                    var pic=new RenderTargetBitmap(870,500,96,96,PixelFormats.Pbgra32);pic.Render((Visual)chatWindow!.Content);
                    var png108=new PngBitmapEncoder();png108.Frames.Add(BitmapFrame.Create(pic));using(var stream108=File.Create(Path.Combine(output,"chat108.png")))png108.Save(stream108);
                    Elements<Button>(chatWindow!).Single(x=>AutomationProperties.GetName(x)=="К игре   /   Esc").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if(chatWindow!=null)throw new Exception("close");Log("PASS chat");
                }finally{HideChat(false);await other108.Hide();await first108.Change(url108,null,System.Net.Http.HttpMethod.Delete);}
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--world107")){
                var dir107=Path.Combine(output,"qa107");cfg=new Pref{Folder=dir107,Nickname="QA_Test",Lite=true};Go(0);
                if(WorldDomain("world: abc-test.e4mc.link")!="abc-test.e4mc.link"||WorldDomain("a.e4mc.link.evil.org")!=null)throw new Exception("domain");
                foreach(var (loader107,mc107) in new[]{("forge","1.6.4"),("forge","1.7.10"),("forge","1.8.9"),("forge","1.12.2"),("forge","1.16.5"),("fabric","1.16.5"),("fabric","1.20.1"),("vanilla","1.12.2")}){
                    var key107=Guid.NewGuid().ToString("N");var p107=new Pack("Дом",mc107,Instance(dir107,key107),"",loader107=="fabric",key107,loader107);
                    Directory.CreateDirectory(p107.Folder);cfg.Packs.Add(p107);SelectPack(p107);
                    InviteFriend((_,_,_)=>throw new Exception("early send"),"Player");Click("Мой мир через интернет");
                    await Until(()=>!Elements<TextBlock>(popup!).Any(x=>x.Text.StartsWith("Проверяем совместимость")),25);
                    Log(loader107+" "+mc107+" "+Elements<TextBlock>(popup!).Last(x=>x.Text.Length>20).Text);
                    if(mc107=="1.12.2"&&loader107=="forge")await Shot("retro107");
                    Click("Закрыть");
                    if(loader107!="vanilla"&&mc107!="1.8.9"&&Environment.GetCommandLineArgs().Contains("--modfiles")){
                        try{
                            var rel=(await ModInstaller.Choices(TunnelProject(p107),mc107,loader107,default)).First(x=>x.Channel=="release");
                            await InstallTunnel(p107,rel.Id,new Progress<(string Text,double Percent)>(),default);
                            if(TunnelFile(p107)==null)throw new IOException("missing mod");
                            Log("Installed "+mc107+" files "+ContentFiles.Read(p107.Folder).Count);
                        }catch(Exception ex){Log("FAIL "+mc107+" "+ex.Message);}
                    }
                }
                Log("DONE world");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--world106")){
                var dir106=Path.Combine(output,"qa106");
                cfg=new Pref{Folder=dir106,Nickname="QA_Test",Lite=true};
                var id106=Guid.NewGuid().ToString("N");var p106=new Pack("Дом","1.20.1",Instance(dir106,id106),"",true,id106,"fabric","0.16.14");
                Directory.CreateDirectory(p106.Folder);cfg.Packs.Add(p106);SelectPack(p106);Manage(p106);
                await Shot("pack106");Click("Мир через интернет");
                await Until(()=>!Elements<TextBlock>(popup!).Any(x=>x.Text.StartsWith("Проверяем совместимость")),26);
                await Shot("world106");Log(Elements<TextBlock>(popup!).Last(x=>x.Text.Length>20).Text);
                if(Locate("Установить e4mc")==null)throw new Exception("no release");
                Click("Закрыть");
                string? address106=null;InviteFriend((_,_,addr)=>address106=addr);
                Elements<TextBox>(popup!).Single().Text="example.e4mc.link";Click("Пригласить");
                if(address106!="example.e4mc.link:25565\n1.20.1")throw new Exception("invite");
                Log("PASS world");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--close105")){
                cfg=new Pref{Folder=Path.Combine(output,"close105"),Nickname="QA105",Lite=true};Go(4);
                foreach(var title in new[]{"О 8to1","Обновления"}){
                    Click(title);await Shot(title=="О 8to1"?"about105":"updates105");
                    Click("Закрыть");
                    if(popup!=null||!Bar.IsEnabled||!Page.IsEnabled||current!=4)throw new Exception(title);
                    Log(title+" PASS");
                }
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--check104")){
                cfg=new Pref{Folder=Path.Combine(output,"check104"),Nickname="QA104",Lite=true};Go(0);
                int calls=0;
                BeforePlay(()=>calls++);Click("Отмена");await Task.Delay(350);
                if(calls!=0)throw new Exception("cancel");
                BeforePlay(()=>calls++);Click("Играть сразу");await Task.Delay(350);
                if(calls!=1)throw new Exception("skip");
                BeforePlay(()=>calls++);await Until(()=>calls>1||Locate("Играть сейчас")!=null,9);
                if(Locate("Играть сейчас")!=null){await Shot("update104");Click("Играть сейчас");Log("prompt");}
                if(calls!=2)throw new Exception("launch count");
                Log("PASS check104");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--steam128")){
                cfg=new Pref{Folder=Path.Combine(output,"steam-test"),Lite=true};
                Directory.CreateDirectory(cfg.Folder);
                var quiet128=new Progress<(string Text,double Percent)>(_=>{});
                int count128=0;
                foreach(var pair128 in SteamBuilds.Keys){
                    string key128=pair128.Version+"-"+pair128.Kind;
                    try{
                        var id128=Guid.NewGuid().ToString("N");
                        var target128=new Pack("Steam",pair128.Version,Instance(cfg.Folder,id128),"",false,id128,pair128.Kind);
                        Directory.CreateDirectory(target128.Folder);cfg.Packs.Add(target128);
                        if(SteamKind(SteamPayload(target128,"10.2.3.4:20012").Split('\n'))!=pair128.Kind)throw new Exception("payload");
                        await InstallSteamFiles(target128,quiet128,default);
                        var mods128=Path.Combine(target128.Folder,"mods");
                        if(Directory.GetFiles(mods128,"multiplayer-*.jar").Length!=1||Directory.GetFiles(mods128,"8to1-invite*.jar").Length!=1)throw new Exception("files");
                        Log(key128+" OK");count128++;
                    }catch(Exception e){Log(key128+" ERROR "+e.Message);}
                }
                Log("Steam "+count128+"/"+SteamBuilds.Count);return;
            }
            if(Environment.GetCommandLineArgs().Contains("--lan127")){
                string data=Directory.CreateDirectory(Path.Combine(output,"lan-"+Guid.NewGuid().ToString("N"))).FullName;
                foreach(string kind in new[]{"forge","fabric"}){
                    using var catalog=new StreamReader(typeof(GameEngine).Assembly.GetManifestResourceStream(kind=="forge"?"ForgeVersions.txt":"FabricVersions.txt")!);
                    var games=catalog.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(x=>kind=="forge"?x.Trim().Split('-')[0]:x.Trim()).Distinct().Where(x=>GameEngine.Supports(x,kind)).ToList();
                    if(games.Count<20)throw new Exception("Incomplete catalog");
                    var counts=new Dictionary<string,int>();
                    foreach(var version in games){
                        string module=WorldBridge.Module(version,kind)??throw new Exception(version);
                        if(!DirectPack(version,kind))throw new Exception(version+" not available");
                        counts[module]=counts.GetValueOrDefault(module)+1;
                        var folder=Directory.CreateDirectory(Path.Combine(data,kind+counts[module]+module)).FullName;
                        var testPack=new Pack("Test",version,folder,"",false,Guid.NewGuid().ToString("N"),kind);
                        if(SteamPack(testPack)){await PrepareLan(testPack,default);}
                        else if(!ModernLan(version,kind))await PrepareLan(testPack,default);
                        else WorldBridge.Install(testPack,true);
                        WorldBridge.Install(testPack,true);
                        var info=new System.Diagnostics.ProcessStartInfo();
                        WorldBridge.Prepare(info,testPack);
                        if(!info.Environment.ContainsKey("EIGHTTOONE_INVITE")||Directory.GetFiles(Path.Combine(folder,"mods"),"8to1-invite-*.jar").Length!=1)throw new Exception(version+" install");
                    }
                    Log(kind+" "+games.Count+" "+string.Join(" ",counts));
                }
                foreach(var (version,kind) in new[]{("1.16.5","forge"),("1.8.9","forge"),("1.16.5","fabric"),("1.20.1","forge"),("1.21.1","fabric"),("26.4.1","fabric"),("26.4.1","forge")}){
                    var folder=Directory.CreateDirectory(Path.Combine(data,"mods-"+kind+version)).FullName;
                    var testPack=new Pack("Test",version,folder,"",false,Guid.NewGuid().ToString("N"),kind);
                    await PrepareLan(testPack,default);
                    Log(kind+" "+version+" "+string.Join(",",Directory.GetFiles(Path.Combine(folder,"mods")).Select(Path.GetFileName)));
                }
                Log("LAN PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--matrix123")){
                foreach(var (version,kind) in new[]{("26.4.1","neoforge"),("26.4.1","forge"),("1.21.1","fabric"),("1.20.1","forge"),("1.19.4","fabric")}){
                    var dir123=Directory.CreateDirectory(Path.Combine(output,"matrix",version+"-"+kind)).FullName;
                    try{
                        var item123=new Pack("Test",version,dir123,"",false,Guid.NewGuid().ToString("N"),kind);
                        await PrepareLan(item123,default);
                        Log(version+" "+kind+" "+string.Join(",",Directory.GetFiles(Path.Combine(dir123,"mods"),"*.jar").Select(Path.GetFileName)));
                    }catch(Exception ex){Log(version+" "+kind+" "+ex.Message);}
                }
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--testlan123")){
                var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"8to1","Library");
                var folder=Directory.CreateDirectory(Path.Combine(output,"testlan123")).FullName;
                var demo123=new Pack("Test","26.4.1",folder,"",false,Guid.NewGuid().ToString("N"),"fabric","0.20.1");
                await PrepareLan(demo123,default);
                await PrepareLan(demo123,default);
                Log("Mod installation PASS");
                var reporter=new Progress<(string Text,double Percent)>(t=>Log(t.Text));
                bool guest=Environment.GetCommandLineArgs().Contains("--guest123");
                using var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);
                if(guest)listener.Start();
                var testInvite=guest?new Invite("127.0.0.1",((System.Net.IPEndPoint)listener.LocalEndpoint).Port,demo123.Version):null;
                using var proc=await GameEngine.LaunchOfflineAsync(root,demo123,"LanTest",reporter,default,testInvite);
                try{
                    if(guest){
                        using var timeout=new CancellationTokenSource(90000);
                        using var socket=await LoginListener.Accept(listener,timeout.Token);
                        Log("Guest login handshake PASS");return;
                    }
                    if(!WorldBridge.Active(proc))throw new Exception("Missing bridge");
                    var logfile=Path.Combine(folder,"logs","latest.log");
                    for(int i=0;i<100&&!proc.HasExited;i++){
                        await Task.Delay(1000);
                        if(!File.Exists(logfile))continue;
                        using var stream=new FileStream(logfile,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
                        using var reader=new StreamReader(stream);
                        var lines=reader.ReadToEnd();
                        if(!lines.Contains("eighttooneinvite")||!lines.Contains("OpenAL initialized"))continue;
                        try{await WorldBridge.Open(proc,default);}catch(IOException ex)when(ex.Message.Contains("одиночный")){Log("Bridge PASS");return;}
                        break;
                    }
                    throw new Exception("Bridge not responding");
                }finally{if(!proc.HasExited){proc.CloseMainWindow();if(!proc.WaitForExit(6000))proc.Kill();}}
            }
            if(Environment.GetCommandLineArgs().Contains("--visual125")){
                cfg=new Pref{Theme=1,Folder=Path.Combine(output,"visual-test"),Nickname="FoxTest",Lite=true,Season="Зима",Weather="Снег",Sky="Ночь",SkyEffect="Оба"};
                Go(0);await Shot("snow");WorldOptions();await Shot("effects");Dismiss();
                Go(4);await Shot("soundsettings");Click("Свои звуки");await Shot("sounds");Dismiss();
                File.WriteAllBytes(ClickFile(false),Wave(false));
                cfg.MyClick=true;cfg.Volume=1;
                if(!Wave(false).SequenceEqual(File.ReadAllBytes(ClickFile(false))))throw new Exception("custom WAV");
                File.WriteAllBytes(ClickFile(true),new byte[16]);cfg.MyConfirm=true;
                if(Wave(true).Length<=44||cfg.MyConfirm)throw new Exception("WAV fallback");
                Log("PASS custom WAV");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--themes124")){
                for(int ix=0;ix<themes.Length;ix++){
                    cfg=new Pref{Theme=ix,Folder=Path.Combine(output,"theme-test"),Nickname="FoxTest",Lite=true,Season="Зима"};
                    var example=new Pack("Выживание","26.4.1",cfg.Folder,"",true,"theme-demo","fabric");
                    cfg.Packs.Add(example);cfg.Active=example.Id;
                    Go(0);await Shot("home"+ix);Go(4);await Shot("settings"+ix);Go(3);await Shot("packs"+ix);
                                        Go(0);Click("Домик");await Shot("house"+ix);Dismiss();
                    Go(4);Click("Классика");await Shot("classic-settings"+ix);
                    if(cfg.Theme!=ix||cfg.Carved||JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Carved)throw new Exception("Classic");
                    Go(0);await Shot("classic"+ix);
                    Go(4);Click("Резные панели");
                    if(cfg.Theme!=ix||!cfg.Carved||!JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Carved)throw new Exception("Carved");
                }
                Log("PASS themes");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--fox-art"))
            {
                cfg=new Pref{Folder=Path.Combine(output,"art"),Nickname="QA",Lite=true,Season="Зима",Sky="Ночь",Theme=1};
                var fox=cfg.Fox;
                int originalTexture = fox.TextureSize;
                int[] wearIds = [4,5,6,16,17,18,19,32,33,34,35,36,37,38,39];
                foreach(int resolution in new[]{16,32,64})
                {
                    fox.TextureSize=resolution;
                    var board=new System.Windows.Controls.Primitives.UniformGrid { Columns=3, Rows=5 };
                    foreach(int wearId in wearIds)
                    {
                        var tile=new Canvas { Width=232,Height=130,Background=C("242C42") };
                        var item=FoxFindArt(wearId,64);
                        Canvas.SetLeft(item,10);Canvas.SetTop(item,31);tile.Children.Add(item);
                        var model=new FoxSave { Hat=FoxSave.HatId(wearId),ExtraWear=wearId>=32?1<<(wearId-32):0 };
                        var portrait=FoxScene(FoxPose(model));
                        Canvas.SetLeft(portrait,72);Canvas.SetTop(portrait,-10);tile.Children.Add(portrait);
                        board.Children.Add(tile);
                    }
                    board.Measure(new Size(696,650));board.Arrange(new Rect(0,0,696,650));
                    var proof=new PngBitmapEncoder();
                    proof.Frames.Add(BitmapFrame.Create(FoxPicture(board)));
                    using var picture=File.Create(Path.Combine(output,$"wear-{resolution}.png"));
                    proof.Save(picture);
                }
                fox.TextureSize=originalTexture;
                fox.Room=0x7fff;
                Array.Fill(fox.Finds,1);
                Array.Fill(fox.BonusFinds,1);
                fox.RoomToy=1;
                fox.PlaceFurniture(true,4);
                fox.Coat=3;
                cfg.Theme=4;
                Palette();
                Go(0);
                WorldOptions();
                Click("Рассвет");
                await Shot("dawn-options");
                Click("Готово");
                await Shot("dawn");
                if(Phase!="Рассвет")throw new Exception("Dawn not selected");
                FoxHouse();
                Click("Облик");
                await Shot("dawn-style");
                Click("Интерьер");
                await Shot("dawn-interior");
                Click("Находки");
                await Shot("dawn-finds");
                Click("Дом");Click("Комната");Click("Игрушки");
                await Shot("dawn-toys");
                Click("Убрать игрушку");
                if (fox.RoomToy!=0) throw new Exception("Toy removal");
                Click("Мяч");
                if (fox.RoomToy!=1) throw new Exception("Toy placement");
                Click("Стиль");Click("Убрать");
                if(fox.HasBed)throw new Exception("Bed not removed");
                await Shot("dawn-floor");
                Click("Поставить");Click("Готово");
                foreach (int grid in new[]{16,32,64})
                {
                    fox.TextureSize=grid;
                    fox.HasBed=false;
                    var plan=fox.FloorPlan;
                    var bare=Den(fox).Source as BitmapSource;
                    fox.FloorPlan=[35,122,189,122,112,135];
                    var shifted=Den(fox).Source as BitmapSource;
                    byte[] PixelsOf(BitmapSource b)
                    {
                        var bytes=new byte[b.PixelWidth*b.PixelHeight*4];
                        b.CopyPixels(bytes,b.PixelWidth*4,0);
                        return bytes;
                    }
                    if (fox.AnchorY(2)!=270 || !PixelsOf(bare!).SequenceEqual(PixelsOf(shifted!)))
                        throw new Exception("Detached shadow left on floor");
                    fox.FloorPlan=plan;
                    fox.HasBed=true;
                    FoxHouse();
                    var layer=Elements<Image>(popup!).First(img=>img.Width==448);
                    var lit=PixelsOf((BitmapSource)layer.Source);
                    Click("Камин");
                    if (!fox.FireOff || lit.SequenceEqual(PixelsOf((BitmapSource)layer.Source)))
                        throw new Exception("Fire light did not switch off");
                    Click("Камин");
                    if (fox.FireOff || !lit.SequenceEqual(PixelsOf((BitmapSource)layer.Source)))
                        throw new Exception("Fire light did not return");
                }
                fox.TextureSize=32;
                cfg.Sky="Ночь";
                fox.WindowStyleId=3;
                fox.Hat=5;
                Go(0);
                FoxHouse();
                await Shot("house-art");
                Click("Фото и звук");
                foreach(int resolution in new[]{16,64,32})
                {
                    Click(resolution+"x");
                    await Shot("texture-"+resolution);
                    var savedFox=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Fox;
                    if(fox.TextureSize!=resolution || savedFox.TextureSize!=resolution)
                        throw new Exception("Texture setting not saved");
                    var roomImage=Elements<Image>(popup!).First(img=>img.Width==448);
                    if(((BitmapSource)roomImage.Source).PixelWidth!=7*resolution)
                        throw new Exception("Wrong preview resolution");
                    Click("Назад");
                    Click("Мини-игры");
                    Click("Рыбалка");
                    CheckTextureGrid();
                    await Shot("pond-"+resolution);
                    Click("Мини-игры");Click("Раскопки");CheckTextureGrid();
                    Click("Мини-игры");Click("Поиск клада");CheckTextureGrid();
                    Click("Мини-игры");Click("Светлячки");CheckTextureGrid();
                    if(resolution==16)await Shot("meadow-16");
                    Click("К лисе");Click("В домик");Click("Фото и звук");
                    void CheckTextureGrid()
                    {
                        Root.UpdateLayout();
                        foreach(var img in Elements<Image>(popup!).Where(img=>img.Width>=52))
                        {
                            if(img.Source is BitmapSource bmp && (img.Width*resolution!=64*bmp.PixelWidth ||
                                img.Height*resolution!=64*bmp.PixelHeight))
                                throw new Exception($"Scale {resolution} for {img.Width}x{img.Height}");
                        }
                    }
                }
                Click("Назад");
                foreach(int resolution in new[]{64,32,16})
                {
                    fox.TextureSize=resolution;
                    fox.PlaceFurniture(false,0);
                    fox.PlaceFurniture(true,1);
                    fox.Hat=5;
                    fox.Coat=fox.Wall=fox.Floor=0;
                    fox.WindowStyleId=3;
                    cfg.Sky="Ночь";
                    cfg.Season="Зима";
                    RenderGallery(resolution);
                }
                var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=8,Rows=7};
                for(int i=0;i<FoxSave.TotalFinds;i++)
                {
                    var icon=FoxFindArt(i,64);
                    if(icon.Source is not BitmapSource bmp || bmp.PixelWidth!=16 || bmp.PixelHeight!=16)
                        throw new Exception($"Wrong size for {i}");
                    var rgba = new uint[256];
                    bmp.CopyPixels(rgba, 64, 0);
                    const uint border = 0xff000000 | VanillaIcons.Ink;
                    bool Fill(int x, int y) => x >= 0 && x < 16 && y >= 0 && y < 16 &&
                        rgba[y * 16 + x] is not (0 or border);
                    if (!rgba.Any(c => c != 0 && c != border)) throw new Exception($"Empty icon {i}");
                    for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        if (Fill(x, y))
                        {
                            if (x is 0 or 15 || y is 0 or 15) throw new Exception($"Clipped icon {i}");
                            continue;
                        }
                        bool touches = Fill(x-1,y) || Fill(x+1,y) || Fill(x,y-1) || Fill(x,y+1);
                        if (rgba[y*16+x] != (touches ? border : 0u))
                            throw new Exception($"Incorrect border on icon {i} at {x},{y}");
                    }
                    var tile=new Border{Child=icon,Background=C((i+i/8)%2==0?"576684":"DCE6EE")};
                    sheet.Children.Add(tile);
                }
                sheet.Measure(new Size(768,672));
                sheet.Arrange(new Rect(0,0,768,672));
                var icons=new PngBitmapEncoder();
                icons.Frames.Add(BitmapFrame.Create(FoxPicture(sheet)));
                using(var stream=File.Create(Path.Combine(output,"icons-16.png")))icons.Save(stream);
                Log("PASS room layers");
                return;
                void RenderGallery(int resolution)
                {
                    var gallery = new System.Windows.Controls.Primitives.UniformGrid { Columns=2, Rows=3 };
                    for(int i=0;i<6;i++)
                    {
                        if(i>0){
                            fox.PlaceFurniture(false,i==1?2:2*i);
                            fox.PlaceFurniture(true,i==1?3:2*i+1);
                            fox.Hat=i==5?7:i;
                            fox.Coat=i;
                            fox.Wall=i%4;
                            fox.Floor=(i+1)%4;
                            fox.WindowStyleId=i%4;
                            cfg.Sky=i%2==0?"Закат":"День";
                            cfg.Season=i%2==0?"Осень":"Лето";
                        }
                        fox.HasBed=i%2==0;
                        fox.RoomToy=i+1;
                        if(i==1 || i==4)cfg.Sky="Рассвет";
                        var room=RoomView(fox,false);
                        foreach(var img in Elements<Image>(room))
                            if(img.Source is BitmapSource bmp && (img.Width*resolution!=64*bmp.PixelWidth || img.Height*resolution!=64*bmp.PixelHeight))
                                throw new Exception("Off-grid room layer");
                        gallery.Children.Add(room);
                    }
                    gallery.Measure(new Size(896,912));
                    gallery.Arrange(new Rect(0,0,896,912));
                    var encoder=new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(FoxPicture(gallery)));
                    using var stream=File.Create(Path.Combine(output,"rooms-"+resolution+".png"));
                    encoder.Save(stream);
                }
            }
            if(Environment.GetCommandLineArgs().Any(arg=>arg is "--fox160" or "--fox-vanilla" or "--fox-detail"))
            {
                cfg=new Pref{Folder=Path.Combine(output,"qa160"),Nickname="QA",Theme=1,Lite=true,Season="Зима"};
                var fox=cfg.Fox;
                fox.Name="Рыжая";
                if(Environment.GetCommandLineArgs().Contains("--fox-vanilla"))fox.TextureSize=16;
                if(Environment.GetCommandLineArgs().Contains("--fox-detail"))fox.TextureSize=64;
                void CheckPanel()
                {
                    Root.UpdateLayout();
                    foreach(var b in Elements<Button>(popup!).Where(b=>b.IsVisible))
                    {
                        var pt=b.TranslatePoint(new Point(),Root);
                        if(pt.X<0||pt.Y<0||pt.X+b.ActualWidth>1153||pt.Y+b.ActualHeight>649)
                            throw new Exception("Outside: "+AutomationProperties.GetName(b));
                    }
                }
                for(int index=0;index<themes.Length;index++)
                foreach(bool carved in new[]{true,false})
                {
                    cfg.Theme=index;cfg.Carved=carved;Palette();Go(0);FoxHouse();CheckPanel();
                    foreach(string tab in new[]{"Облик","Интерьер","Находки","Дом"}){Click(tab);CheckPanel();}
                    Click("Комната");CheckPanel();Click("Игрушки");CheckPanel();Click("Готово");
                    foreach(string section in new[]{"Гардероб","Забота","Книга находок","Достижения","Экспедиции","Фото и звук"})
                    {
                        Click(section);CheckPanel();FoxHouse();
                    }
                    Click("Мини-игры");CheckPanel();
                    if(carved&&index==1)await Shot("games160");
                    Click("Рыбалка");CheckPanel();Click("Мини-игры");
                    Click("Раскопки");CheckPanel();Click("Мини-игры");
                    Click("Поиск клада");CheckPanel();Click("Мини-игры");Click("В домик");
                    Click("Комната");Click("Мебель");CheckPanel();Click("Готово");
                    Click("Альбом");CheckPanel();Dismiss();
                }
                Log("PASS themes x 2");
                cfg.Theme=1;cfg.Carved=true;Palette();Go(0);FoxHouse();
                if(!fox.MoveAnchor(0,94,258)||!fox.MoveAnchor(1,226,240)||fox.MoveAnchor(0,170,250))
                    throw new Exception("Plan collision");
                var layout=fox.FloorPlan;
                var visit160=ReadCard(WriteCard(FoxCard(fox)))!.Visitor();
                if(!visit160.FloorPlan.SequenceEqual(layout))throw new Exception("Postcard plan");
                fox.FloorPlan=[1,1,1,1,1,1];
                if(!fox.FloorPlan.SequenceEqual(layout))throw new Exception("Bad plan");
                Click("Комната");Click("Мебель");await Shot("move160");
                Click("Стиль");Click("Хвоя");Click("Сланец");Click("Вернуть");
                if(fox.Wall!=0||fox.Floor!=0||!fox.FloorPlan.SequenceEqual(layout))throw new Exception("Reset");
                Click("Готово");Click("Мини-игры");Click("Рыбалка");await Shot("lake160");
                Click("Тянуть");
                await Until(()=>Elements<TextBlock>(popup!).Any(t=>t.Text=="Клюёт! Тяни!"),8);
                Click("Тянуть");await Shot("fish160");
                if(fox.GamesWon!=1||fox.CaughtFirefly!=false)throw new Exception("Fishing");
                Click("Мини-игры");Click("Раскопки");
                var pairs=Elements<Button>(popup!).Where(b=>b.Tag is int).GroupBy(b=>(int)b.Tag)
                    .Select(g=>g.Select(AutomationProperties.GetName).ToArray()).ToArray();
                Click(pairs[0][0]);Click(pairs[1][0]);
                foreach(var pair in pairs){Click(pair[0]);Click(pair[1]);}
                await Shot("dig160");
                Click("Мини-игры");Click("Поиск клада");
                var target=Elements<Button>(popup!).Single(b=>b.Tag is 1);
                Click(AutomationProperties.GetName(Elements<Button>(popup!).First(b=>b.Tag is 0)));
                await Shot("treasure160");
                Click(AutomationProperties.GetName(target));
                Click("Мини-игры");Click("Светлячки");
                for(int hit=0;hit<3;hit++)Click("Светлячок");
                if(fox.GamesWon!=4||fox.CaughtFirefly!=true||fox.Memories.Count!=4||fox.Nature!=2||fox.Trust!=4)
                    throw new Exception("Mini games");
                Click("К лисе");Click("В домик");Click("Альбом");await Shot("album160");
                var saved=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Fox;
                if(saved.GamesWon!=4||saved.Memories.Count!=4||saved.Nature!=2||!saved.FloorPlan.SequenceEqual(layout))
                    throw new Exception("Save reload");
                for(int n=0;n<55;n++){saved.Learn(3);saved.Remember("Session "+n,21);}
                if(saved.Memories.Count!=48||saved.Nature!=3||saved.Habits.Length!=12)throw new Exception("History");
                var id160=Guid.NewGuid().ToString("N");
                var pack160=new Pack("Полёт","1.21.1",Instance(cfg.Folder,id160),"",false,id160);
                cfg.Packs.Add(pack160);
                var shots160=Directory.CreateDirectory(Path.Combine(pack160.Folder,"screenshots"));
                playingPack=id160;gameStartedUtc=DateTime.UtcNow.AddMinutes(-10);
                File.Copy(Path.Combine(output,"lake160.png"),Path.Combine(shots160.FullName,"test.png"));
                RememberSession(120);playingPack=null;
                if(MemoryPhoto(fox.Memories[0])==null||MemoryPhoto(fox.Memories[0] with{Picture="../other.png"})!=null)
                    throw new Exception("Album photo");
                FoxAlbum();CheckPanel();await Shot("picture160");
                var card160=FoxCard(fox) with {Name="СамаяХитраяЯЯЯ",Collection=(1UL<<56)-1,End=FoxNow+60,Route=2};
                if(ReadCard(WriteCard(card160))?.Visitor().FloorPlan.SequenceEqual(layout)!=true)
                    throw new Exception("Full postcard");
                if(social!=null)
                {
                    ViewFoxCard(social,new Social.Bond(Guid.Empty,Guid.Empty,Guid.Empty,true,null),"Тест",card160,false);
                    CheckPanel();await Shot("visit160");Click("В альбом");
                    if(fox.Memories[0].Visit==null)throw new Exception("Visit album");
                }
                Log("PASS Fox 160");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--firefly"))
            {
                cfg=new Pref{Folder=Path.Combine(output,"qaFly"),Nickname="QA",Lite=true,Theme=1};
                Go(0);
                FoxPlay();
                await Shot("firefly");
                var bug=Locate("Светлячок")!;
                var sprite=(BitmapSource)((Image)bug.Content).Source;
                var rgba=new byte[sprite.PixelWidth*sprite.PixelHeight*4];
                sprite.CopyPixels(rgba,sprite.PixelWidth*4,0);
                if(rgba[3]!=0 || !rgba.Where((_,i)=>i%4==3).Any(a=>a>0&&a<255))throw new Exception("Glow alpha");
                for(int hit=0;hit<3;hit++)
                {
                    var x=Canvas.GetLeft(bug);
                    if(x<0||x+bug.ActualWidth>584||Canvas.GetTop(bug)+bug.ActualHeight>108)throw new Exception("Bounds");
                    Click("Светлячок");
                    if(hit<2&&x==Canvas.GetLeft(bug))throw new Exception("Move");
                }
                await Shot("firefly-done");
                if(bug.IsVisible||Locate("Ещё раз")?.IsVisible!=true)throw new Exception("Finish");
                Click("Ещё раз");
                Root.UpdateLayout();
                if(Locate("Светлячок")?.IsVisible!=true)throw new Exception("Replay");
                Click("К лисе");
                if(Locate("Светлячки")==null)throw new Exception("Return");
                Log("PASS Firefly");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--test150"))
            {
                cfg=new Pref{Folder=Path.Combine(output,"qa150"),Nickname="QA",Lite=true,Theme=3,Carved=true};
                Go(3);
                var user150=Guid.NewGuid();var friend150=Guid.NewGuid();
                var pin150=Guid.NewGuid();
                var lobby150=new Lobby("owner",3,pin150,[
                    new(user150,"Snow", "owner",false,false,null),new(friend150,"Fox","member",true,false,null)],
                    [new(pin150,user150,"Сборка  /  Тайга  /  1.20.1",DateTimeOffset.UtcNow,true,null,0)]);
                PartyPanel(()=>lobby150,user150,()=>{},()=>{},_=>{},value=>lobby150=lobby150 with
                    {members=[lobby150.members[0] with{ready=value},lobby150.members[1]]},
                    ()=>lobby150=lobby150 with{epoch=4,members=lobby150.members.Select(m=>m with{ready=false}).ToArray()});
                await Shot("party150");Click("Я готов");
                await Until(()=>Locate("Не готов")!=null,3);
                Click("Сбросить");
                await Until(()=>Locate("Я готов")!=null,3);
                if(lobby150.epoch!=4||lobby150.members.Any(m=>m.ready))throw new Exception("Reset lobby");
                Click("Закрыть");
                var card150=new PlayerCard("Строим город у озера","Тайга","Искра",1,2,1,18,4);
                if(ReadPlayerCard(EncodeCard(card150))!=card150)throw new Exception("Card");
                PlayerPanel("Snow",card150);await Shot("card150");Dismiss();
                EditPlayerCard(_=>{},3600);await Shot("edit150");Dismiss();
                DuoPanel("Snow",3800);await Shot("duo150");Dismiss();
                var samples150=Enumerable.Repeat((byte)128,MaxVoice).ToArray();
                if(VoiceWave(samples150).Length!=MaxVoice+44||VoicePrefix.Length+Convert.ToBase64String(samples150).Length>180000)
                    throw new Exception("Voice encoding");
                VoicePanel("Snow",_=>{},samples150);await Shot("voice150");Dismiss();
                var id150=Guid.NewGuid().ToString("N");
                var pack150=new Pack("Тайга","1.20.1",Instance(cfg.Folder,id150),"",false,id150,"vanilla");
                cfg.Packs.Add(pack150);cfg.Active=id150;
                Directory.CreateDirectory(pack150.Folder);
                var payload150=await Manifest(pack150);
                var spec150=InspectShare(Convert.FromBase64String(payload150));
                if((await Differences(pack150,spec150,default)).Count!=0)throw new Exception("False mismatch");
                var folder150=Directory.CreateDirectory(Path.Combine(pack150.Folder,"mods"));
                File.WriteAllText(Path.Combine(folder150.FullName,"test.jar"),"sample");
                if((await Differences(pack150,spec150,default)).Count!=1)throw new Exception("Missed mismatch");
                SyncPanel(payload150);Click("Тайга   /   Vanilla 1.20.1");
                await Until(()=>Locate("Отдельная копия")!=null,4);
                await Shot("compare150");Dismiss();
                DirectAccept("8to1-direct-v1\n1.12.2\nforge\n"+new string('A',64)+"\nreserve",
                    new Social.Letter(friend150,"Test",DateTimeOffset.UtcNow,null,pin150,"join"),pin150);
                await Shot("invite150");Dismiss();
                if(SteamKind(("10.1.2.3:20002\n1.12.2\nsteam-p2p").Split('\n'))!="forge")throw new Exception("Steam");
                foreach(var steam150 in SteamBuilds.Keys)
                {
                    var game150=pack150 with{Version=steam150.Version,ModLoader=steam150.Kind};
                    if(SteamKind(SteamPayload(game150,"10.1.2.3:20002").Split('\n'))!=game150.Kind)
                        throw new Exception("Steam kind");
                }
                var log150=Directory.CreateDirectory(Path.Combine(pack150.Folder,"logs"));
                var steamLog=Path.Combine(log150.FullName,"latest.log");
                File.WriteAllText(steamLog,"[System] [CHAT] [multiplayer] World open: 10.1.2.3:20002\n");
                if(SteamWorld(pack150,DateTime.UtcNow.AddSeconds(-5))==null)throw new Exception("Steam address");
                File.AppendAllText(steamLog,"[multiplayer] World closed\n");
                if(SteamWorld(pack150,DateTime.UtcNow.AddSeconds(-5))!=null)throw new Exception("Stale world");
                if(InviteCaption("Напрямую с резервом",true)!="Связь"||InviteCaption("Игра",true)!="Скопировать адрес"
                    ||InviteCaption("Напрямую",false)!="Принять")throw new Exception("Invite actions");
                Log("PASS UI and Steam invite");
                using var limit150=new CancellationTokenSource(45000);
                await Task.Run(()=>DirectSelfTest.Run(limit150.Token));
                Log("PASS Direct");
                await Task.Run(()=>DirectSelfTest.EarlyDisconnect(limit150.Token));
                Log("PASS early disconnect");
                await Task.Run(()=>DirectSelfTest.Relay(limit150.Token));
                Log("PASS Relay");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--smart140"))
            {
                cfg=new Pref{Folder=Path.Combine(output,"qa140"),Nickname="QA",Lite=true,Theme=1,Carved=true};
                Go(3);await Shot("packs140");Click("Собрать за меня");
                var request140=Elements<TextBox>(popup!).First();
                request140.Text="Природа, деревни, рюкзак, мини-карта и оптимизация";
                await Shot("builder140");
                Click("Подобрать моды");
                await Until(()=>Locate("Только создать")!=null||Locate("Изменить запрос")!=null,110);
                await Shot("preview140");
                Click("Только создать");
                var test=ActivePack!;
                Log("Selected: "+string.Join(", ",cfg.PlannedMods[test.Id].Values));
                Preflight(test,()=>throw new Exception("queue ignored"));
                await Until(()=>Locate("Скачать моды и зависимости")!=null);
                Click("Закрыть");
                Log("PASS queue warning");
                var mods140=Directory.CreateDirectory(Path.Combine(test.Folder,"mods")).FullName;
                void Jar140(string name)
                {
                    using var zip=ZipFile.Open(Path.Combine(mods140,name),ZipArchiveMode.Create);
                    using var output140=new StreamWriter(zip.CreateEntry("fabric.mod.json").Open());
                    output140.Write("{\"id\":\"samplemod\",\"depends\":{\"fabric-api\":\"*\"}}");
                }
                Jar140("test1.jar");Jar140("test2.jar");
                var scan=CheckPack(test);
                if(!scan.Issues.Any(x=>x.Error)||!scan.Issues.Any(x=>x.Project=="P7dR8mSH"))throw new Exception("metadata");
                Manage(test);await Shot("manage140");
                var logs140=Directory.CreateDirectory(Path.Combine(test.Folder,"crash-reports"));
                File.WriteAllText(Path.Combine(logs140.FullName,"crash-test.txt"),"java.lang.OutOfMemoryError: Java heap space");
                string hint140=ExitHint(test,DateTime.UtcNow.AddSeconds(-5));
                if(!hint140.Contains("ОЗУ")||ExitHint(test,DateTime.UtcNow.AddDays(1)).Contains("ОЗУ"))throw new Exception("stale");
                Diagnose(test,hint140);await Until(()=>Locate("Отключить")!=null);await Shot("health140");
                Click("Отключить");Click("Применить");
                await Until(()=>!Busy&&Locate("История")!=null);
                if(CheckPack(test).Files.Count!=1)throw new Exception("disable");
                Click("История");await Shot("history140");Click("Откатить исправление");Click("Применить");
                await Until(()=>!Busy&&Locate("История")!=null);
                if(CheckPack(test).Files.Count!=2)throw new Exception("restore");
                Log("PASS repair and restore");
                Click("Установить зависимость");Click("Применить");
                await Until(()=>!Busy,80);
                if(finished.First().Failed)throw new Exception(finished.First().Detail);
                await Until(()=>Locate("История")!=null);
                if(CheckPack(test).Issues.Any(i=>i.Project=="P7dR8mSH"))throw new Exception("install dependency");
                Log("PASS dependency repair");
                Dismiss();
                var fresh=Guid.NewGuid().ToString("N");
                var target140=test with{Id=fresh,Folder=Instance(cfg.Folder,fresh),Name="Test downloads"};
                cfg.Packs.Add(target140);
                cfg.PlannedMods[fresh]=new(cfg.PlannedMods[test.Id]);
                Manage(target140);
                DownloadPlanned(target140);
                await Until(()=>!Busy,180);
                if(finished.First().Failed)throw new Exception(finished.First().Detail);
                var actual=CheckPack(target140,true);
                Log("Real downloads: "+actual.Files.Count+" / "+string.Join(", ",actual.Issues.Select(i=>i.Message)));
                if(actual.Files.Count<2||actual.Issues.Any(x=>x.Error))throw new Exception("install");
                if(actual.Issues.Count>0)throw new Exception("Unexpected mod warnings");
                cfg.Theme=0;cfg.Carved=false;Go(3);
                Manage(target140);await Shot("ready140");
                bool proceeded=false;
                Preflight(target140,()=>proceeded=true);
                await Until(()=>proceeded);
                StatsFor(target140).Failures=2;
                Preflight(target140,()=>throw new Exception("preflight bypass"));
                await Until(()=>Locate("Запустить всё равно")!=null);await Shot("safe140");
                Click("Закрыть");
                Dismiss();
                var forge140=test with{Id=fresh,ModLoader="forge",Fabric=false,Folder=Instance(Path.Combine(output,"forge140"),fresh)};
                var fdir=Directory.CreateDirectory(Path.Combine(forge140.Folder,"mods")).FullName;
                using(var archive=ZipFile.Open(Path.Combine(fdir,"sample.jar"),ZipArchiveMode.Create))
                using(var writer=new StreamWriter(archive.CreateEntry("META-INF/mods.toml").Open()))
                    writer.Write("[[mods]]\nmodId=\"sample\"\n[[dependencies.sample]]\nmodId=\"architectury\"\nmandatory=true\n");
                if(!CheckPack(forge140).Issues.Any(i=>i.Project=="lhGA9TYQ"))throw new Exception("Forge dependency");
                File.WriteAllText(Path.Combine(fdir,"broken.jar"),"test");
                if(!CheckPack(forge140).Issues.Any(i=>i.File=="broken.jar"&&i.Error))throw new Exception("damaged archive");
                if(!Health.Analyze("UnsupportedClassVersionError").Contains("Java")||
                    !Health.Analyze("GLFW error 65542").Contains("OpenGL")||
                    !Health.Analyze("ShaderCompileException").Contains("шейдер"))throw new Exception("crash category");
                Log("PASS smart140");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--fox130")){
                cfg=new Pref{Folder=Path.Combine(output,"qafox"),Nickname="FoxTest",Lite=true,Season="Зима",Sky="Ночь",Theme=1};
                CheckFoxProgress();
                Go(0);await Shot("door");Click("Погладить лису");Click("Домик");await Shot("hub");
                Click("Гардероб");Click("Рюкзак");Click("Бант");Click("Песочная");await Shot("wardrobe");
                if(cfg.Fox.Coat!=4||cfg.Fox.ExtraWear!=5)throw new Exception("wardrobe");
                FoxHouse();Click("Комната");await Shot("room-editor");
                FoxHouse();Click("Забота");await Shot("care");
                FoxHouse();Click("Достижения");await Shot("achievements");
                FoxHouse();Click("Фото и звук");await Shot("photo");
                FoxHouse();Click("Книга находок");await Shot("book");
                FoxHouse();Click("Экспедиции");await Shot("trips");Click("Лес");await Shot("away");
                var f130=cfg.Fox;
                var card130=ReadCard(WriteCard(FoxCard(f130,true)))!;
                if(card130.End!=f130.JourneyEnd||card130.Visitor().ExtraWear!=5||ReadCard(Postmark+"?")!=null)throw new Exception("card");
                if(social!=null){
                    ViewFoxCard(social,new Social.Bond(Guid.Empty,Guid.Empty,Guid.Empty,true,null),"Игрок",card130,false);
                    await Shot("postcard");
                    Click("Позвать на главную");await Shot("guest");
                }
                f130.JourneyEnd=FoxNow-1;
                FoxJourneys();Click("Забрать находки");await Shot("claim");
                if(!f130.HasFind(20))throw new Exception("claim");
                Go(0);await Shot("guests");
                cfg.Lite=false;cfg.Season="Лето";cfg.Sky="День";cfg.Theme=0;Go(0);await Shot("summer");FoxHouse();await Shot("lightroom");
                Array.Fill(cfg.Fox.Finds, 1);
                Array.Fill(cfg.Fox.BonusFinds, 1);
                FoxHouse();Click("Книга находок");
                Click("Домик");await Shot("items1");
                Click("Вещи и походы");await Shot("items2");
                Click("Сезоны и облик");await Shot("items3");
                Click("Интерьер и игры");await Shot("items4");
                Log("PASS fox130");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--fox100")){
                cfg=new Pref{Folder=Path.Combine(output,"qafox"),Nickname="FoxTest",Lite=true};
                Go(0);await Shot("home");Click("Погладить лису");Click("Домик");await Shot("den");Click("Облик");Click("Снежная");Click("Готово");
                var f=cfg.Fox;
                if(f.Earn(1799)||!f.Earn(1)||f.Gifts!=1)throw new Exception("timer");
                f.Earn(19*1800);Go(0);Click("Домик");await Shot("gifts");
                for(int i=20;i>0;i--)Click("Открыть подарок   "+i);
                if(f.Finds.Any(x=>x!=1))throw new Exception("collection");
                var legacy=JsonSerializer.Deserialize<FoxSave>(JsonSerializer.Serialize(new{Finds=new[]{1,2,3,4,5,6,7},Hat=3,Room=63,Time=555}))!;
                if(legacy.Finds.Length!=20||legacy.Finds[6]!=7||legacy.Finds[7]!=0||legacy.Time!=555||legacy.Room!=63||legacy.Hat!=3)throw new Exception("migration");
                Log("Migration PASS");
                Click("Интерьер");await Shot("decor");Click("Радио");Click("Радио");
                Click("Облик");if(f.Hat!=7)Click("Наушники");await Shot("headset");Click("Находки");await Shot("collection");
                Click("Облик");if(f.Hat!=3)Click("Корона");Click("Интерьер");await Shot("room");Click("Готово");
                if(JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Fox.Hat!=3)throw new Exception("save");
                Go(4);await Shot("settings101");Click("Обновления");await Until(()=>Locate("Проверить обновления")?.IsEnabled==true);await Shot("update");Log(Elements<TextBlock>(popup!).FirstOrDefault(t=>t.Text.Contains("Обновлений"))?.Text??"check update screenshot");Dismiss();Go(0);f.Time=1799;session=new();counted=0;watch.Restart();Click("Домик");
                await Until(()=>Locate("Открыть подарок   1")!=null,6);
                await Shot("timer");Click("Открыть подарок   1");Click("Готово");TrackTime(true,0);
                if(f.Gifts!=0||f.Finds.Sum()!=21)throw new Exception("reward");
                Log("PASS fox");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--friends98")){
                var token=Guid.NewGuid().ToString("N");var temp=Path.Combine(output,token);
                var account="qa"+token[..10];var password=Guid.NewGuid().ToString("N")+"!Aa7";
                cfg=new Pref{Folder=temp,Nickname="FoxOne",Lite=true};
                social?.Dispose();social=new Social(Social.Production,temp);
                var first=social;
                await first.Guest();var priorUser=first.Me;Log(priorUser.ToString());
                using var second=new Social(Social.Production,Path.Combine(temp,"second"));
                await second.Guest();Log(second.Me.ToString());
                var shortId=(await first.Read<Social.Player>("players")).Single().friend_code;
                await second.Change("rpc/invite_code",new{code=shortId.ToLowerInvariant().Insert(5,"-")});
                Go(0);Click("Друзья");await Shot("friends98");
                void FillAccount(){
                    Elements<TextBox>(Page).Single().Text=account;
                    foreach(var pw in Elements<PasswordBox>(Page))pw.Password=password;
                }
                FillAccount();await Shot("mask98");Click("Создать аккаунт");await Until(()=>!socialBusy);
                if(!first.Registered){Log(Elements<TextBlock>(Page).Last().Text);throw new Exception("registration");}
                if(first.Me!=priorUser||first.Login!=account)throw new Exception("lost identity");
                await Until(()=>Locate("Принять")!=null&&!socialBusy);Click("Принять");await Until(()=>Locate("Отправить")!=null&&!socialBusy);
                Click("Мой код");await Shot("code98");Click("Закрыть");Log("registration, migration PASS");
                Go(0);Click("Изменить ник");Elements<TextBox>(popup!).Single().Text="FoxTwo";Click("Сохранить");
                Click("Изменить ник");await Shot("names98");Click("Выбрать");
                if(cfg.Nickname!="FoxOne"||!cfg.SavedNicks.Contains("FoxTwo"))throw new Exception("nicks");
                Go(13);await Until(()=>Locate("Отправить")!=null&&!socialBusy);
                var visible=(await second.Read<Social.Player>("players")).Single(x=>x.id==priorUser);
                if(visible.login!=account||visible.nick!=account)throw new Exception("nickname leaked");
                Log("nick switch PASS");
                Click("Профиль");Click("Выйти");await Until(()=>Locate("Войти")!=null&&!socialBusy);await Shot("login98");
                FillAccount();Elements<PasswordBox>(Page).Single().Password=password+"x";Click("Войти");
                await Until(()=>!socialBusy);
                if(first.Registered||!Elements<TextBlock>(Page).Any(x=>x.Text.Contains("Неверный логин")))throw new Exception("wrong password");
                Log("reject incorrect password PASS");
                FillAccount();Click("Войти");await Until(()=>Locate("Отправить")!=null&&!socialBusy);
                using(var again=new Social(Social.Production,temp)){
                    if(again.Me!=priorUser||again.Login!=account)throw new Exception("reopen");
                }
                var pair=(await first.Read<Social.Bond>("bonds")).Single();
                if(!pair.accepted)throw new Exception("friends");
                await first.Change("bonds?id=eq."+pair.id,null,System.Net.Http.HttpMethod.Delete);
                await first.SignOut();
                Log("PASS login");
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--boost96")){
                var root=Path.Combine(output,"boost-"+Guid.NewGuid().ToString("N"));
                cfg=new Pref{Folder=root,Nickname="QA_96",Lite=true};
                if(ProfileChunks(4,16,"RTX")!=6||ProfileChunks(16,12,"Intel UHD")!=8||ProfileChunks(32,16,"GeForce RTX 4070")!=16)throw new Exception("hardware");
                foreach(var (loader,mc) in new[]{("forge","1.8.9"),("fabric","1.21.1"),("forge","1.20.1"),("neoforge","1.21.1"),("vanilla","1.21.1")})
                {
                    var boostKey=Guid.NewGuid().ToString("N");var demo=new Pack("Дом у реки",mc,Instance(root,boostKey),"-Xmx3G",loader=="fabric",boostKey,loader);
                    cfg.Packs.Add(demo);Directory.CreateDirectory(demo.Folder);SelectPack(demo);
                    var path=Path.Combine(demo.Folder,"options.txt");
                    const string raw="renderDistance:23\ncustom:1\n";File.WriteAllText(path,raw);
                    Manage(demo);Click("Оптимизация");
                    await Until(()=>Locate("Только моды")!=null||Locate("Применить графику")!=null,70);
                    await Shot(loader+mc);
                    if(loader!="vanilla"){
                        Click("Только моды");await Until(()=>!Busy,120);
                        Log(finished.First().Detail);
                        if(File.ReadAllText(path)!=raw||File.Exists(UndoPath(demo))||ActivePack!.Args!=demo.Args)throw new Exception("Mod-only settings");
                        if(!ContentFiles.Read(demo.Folder).Any())throw new Exception("No mods");
                        Click("Оптимизация");await Until(()=>Locate("Применить графику")!=null||Locate("Только моды")!=null,70);
                    }
                    Click("Больше FPS");Click("Применить графику");await Until(()=>!Busy);
                    if(!File.ReadAllText(path).Contains("renderDistance:6")||File.ReadAllText(path).Contains("simulationDistance:")!=(mc!="1.8.9"))throw new Exception("Graphics");
                    Click("Оптимизация");Click("Откат настроек");
                    if(!File.ReadAllText(path).Contains("renderDistance:23")||!File.ReadAllText(path).Contains("custom:1"))throw new Exception("Restore");
                    var before=File.ReadAllText(path);var boosted=Adjust(demo,0,2,false);
                    if(File.ReadAllText(path)!=before||Adjust(boosted,0,0,true).Args!=demo.Args)throw new Exception("Memory");
                    Log(loader+" "+mc+" PASS");
                }
                var comboId=Guid.NewGuid().ToString("N");
                var combo=new Pack("Проверка","1.21.1",Instance(root,comboId),"-Xmx2G",true,comboId,"fabric");
                cfg.Packs.Add(combo);Directory.CreateDirectory(combo.Folder);SelectPack(combo);Manage(combo);
                Click("Оптимизация");await Until(()=>Locate("Моды и графика")!=null);Click("Больше FPS");Click("Моды и графика");await Until(()=>!Busy,120);
                var comboFile=Path.Combine(combo.Folder,"options.txt");
                if(!File.ReadAllText(comboFile).Contains("renderDistance:6")||ContentFiles.Read(combo.Folder).Count()<3||ActivePack!.Args!=combo.Args)throw new Exception("Combined");
                RestoreTuning(combo);
                if(File.Exists(comboFile)||!ContentFiles.Read(combo.Folder).Any())throw new Exception("Rollback");
                if(BlockReason(new BoostMod("Sodium","AANobbMI","sodium"),["OptiFine_1.21.jar"])==null)throw new Exception("Conflict");
                Log("Combined PASS");Log("BOOST PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--ui95")){
                cfg=new Pref{Folder=Path.Combine(output,"qa95-"+Guid.NewGuid().ToString("N"))};
                Go(0);LocalProfile(true);await Shot("welcome");
                Elements<TextBox>(popup!).First().Text="Fox_81";Click("Светлая");Click("Продолжить");await Shot("home95");
                latestNotice=null;noticeTimer?.Stop();Go(0);await Shot("start95");
                var key=Guid.NewGuid().ToString("N");
                var demo=new Pack("Дом у реки","1.21.1",Instance(cfg.Folder,key),"",true,key,"fabric");
                cfg.Packs.Add(demo);Directory.CreateDirectory(demo.Folder);SelectPack(demo);
                cfg.PlannedMods[key]=new(){{"P7dR8mSH","Fabric API"}};
                for(int i=0;i<5;i++){cfg.Theme=i;Go(3);await Shot("theme"+i);}
                Manage(demo);
                var wait=new TaskCompletionSource();
                Work("Дом у реки",async(progress,ct)=>{progress.Report(("Проверка",56));await wait.Task;return "Готово";});
                await Shot("progress");
                if(route.PageId!=9)throw new Exception("Jump to downloads");
                wait.SetResult();await Until(()=>!Busy);await Shot("success");
                Work("Тест",(_,_)=>throw new IOException("Недоступен файл"));await Shot("error");
                Click("Статус загрузки");await Shot("detail");Dismiss();
                if(route.PageId!=9)throw new Exception("Navigation");
                Click("+ Добавить");await Until(()=>Locate("Добавить Sodium")!=null);Click("Добавить Sodium");await Shot("quick");
                if(!Planned(demo,"AANobbMI"))throw new Exception("Quick button");
                Go(3);await Shot("collection95");
                Go(0);await Shot("main95");
                Log("UI PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--mods92")){
                var key=Guid.NewGuid().ToString("N");
                var root=Path.Combine(output,"qa92-"+key);
                var demo=new Pack("Test","1.8.9",Instance(root,key),"",false,key,"forge");
                Directory.CreateDirectory(demo.Folder);
                cfg=new Pref{Folder=root,Nickname="Tester_92",Packs=[demo],Active=key};
                var mods=cfg.PlannedMods[key]=new(){{"zV5r3pPn","3D Skin Layers"},{"!","Invalid test"},{"u6dRKJwZ","JEI"},{"1bokaNcj","Xaero"},{"Kp2uclYl","InventoryHUD+"}};
                Manage(demo);DownloadPlanned(demo);await Until(()=>!Busy,150);
                Log(finished.First().Detail);
                foreach(var asset in ContentFiles.Read(demo.Folder))Log(asset.path);
                if(mods.Count!=1||!mods.ContainsKey("!")||ContentFiles.Read(demo.Folder).Count()<4)throw new Exception("Queue");
                Log("PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--flow90")){
                cfg=new Pref{Folder=Path.Combine(output,"qa-"+Guid.NewGuid().ToString("N")),Nickname="Tester_90",Lite=true};
                Go(0);await Shot("home90");
                Go(3);await Shot("packs90");Click("Создать сборку");
                Elements<TextBox>(Page).First().Text="Моя сборка";await Shot("name90");Click("Далее  /  Версия игры");
                await Until(()=>Locate("Релизы")!=null);Elements<TextBox>(Page).First().Text="1.21.1";
                await Shot("version90");Click("1.21.1 · Выбрать");await Shot("loader90");
                Click("Назад");await Until(()=>Locate("1.21.1 · Выбрать")!=null);
                Click("Вперёд");Click("Создать сборку");await Shot("pack90");
                var pack=cfg.Packs.Single();
                if(pack.Name!="Моя сборка" || pack.Kind!="fabric" || Matches(pack.Version,pack.Kind).Length!=0)throw new Exception("Separate instances");
                Click("+ Добавить");
                await Until(()=>Locate("Показать ещё")!=null);await Shot("catalog90");
                Click("Показать ещё");await Until(()=>route.Offset>=40);
                Click("Назад");if(route.Id!=pack.Id || route.PageId!=9)throw new Exception("Wrong pack");
                Click("Вперёд");if(route.Offset!=40||route.Id!=pack.Id)throw new Exception("Lost page");
                foreach(var category in new[]{"Шейдеры","Ресурспаки","Датапаки","Готовые сборки","Моды"}){
                    Click(category);await Until(()=>Locate("Показать ещё")!=null);
                    Click("Показать ещё");await Until(()=>route.Offset>=40);
                    Log(category+" "+route.Offset);
                }
                Elements<TextBox>(Page).First().Text="Fabric API";Click("Найти");
                await Until(()=>Locate("Добавить")!=null);
                if(route.SelectedProject!="P7dR8mSH")throw new Exception("No Fabric API: "+route.SelectedProject);
                Click("Добавить");
                if(Busy || Locate("Добавлено")?.IsEnabled!=false || ContentFiles.Read(pack.Folder).Any())throw new Exception("Premature install");
                if(!JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.PlannedMods[pack.Id].ContainsKey("P7dR8mSH"))throw new Exception("Not saved");
                await Shot("planned91");
                Click("К сборке");Click("Fabric API · Убрать");
                if(Planned(pack,"P7dR8mSH"))throw new Exception("Removal failed");
                Click("Назад");Click("Добавить");
                Elements<TextBox>(Page).First().Text="Sodium";Click("Найти");
                await Until(()=>Locate("Добавить")!=null);
                if(route.SelectedProject!="AANobbMI")throw new Exception("Sodium not found");
                Click("Добавить");Click("К сборке");await Shot("queue91");
                Click("Скачать всё  (2)");if(route.PageId!=9)throw new Exception("Unexpected downloads");
                await Until(()=>!Busy,90);
                if(Planned(pack,"P7dR8mSH")||!ContentFiles.Read(pack.Folder).Any(r=>r.Project=="AANobbMI"))throw new Exception(finished.First().Detail);
                Log("Queue PASS");
                await Until(()=>ContentFiles.Read(pack.Folder).Any(r=>r.Project=="P7dR8mSH"),90);
                Log("Fabric API installed");
                await Until(()=>!Busy);Dismiss();Manage(pack);await Shot("installed90");
                Go(3);await Shot("my90");
                Click("Создать сборку");
                Elements<TextBox>(Page).First().Text="Вторая сборка";Click("Далее  /  Версия игры");
                await Until(()=>Locate("Релизы")!=null);Elements<TextBox>(Page).First().Text="1.21.1";
                Click("1.21.1 · Выбрать");Click("Создать сборку");
                if(cfg.Packs.Count!=2||pack.Folder==ActivePack!.Folder||ContentFiles.Read(ActivePack.Folder).Any())throw new Exception("Leaked files");
                Manage(pack);Click("Ресурспаки");Click("+ Добавить");
                if(route.Id!=pack.Id||route.Kind!="resourcepack"||ActivePack==pack)throw new Exception("Pinned pack");
                Click("Назад");if(route.Kind!="resourcepacks")throw new Exception("Lost tab");
                Click("Шейдеры");Click("+ Добавить");
                if(route.Id!=pack.Id||route.Kind!="shader")throw new Exception("Shader target");
                Click("Назад");Click("Датапаки");Click("+ Добавить");
                if(route.Id!=pack.Id||route.Kind!="datapack")throw new Exception("Data target");
                Log("Separate packs PASS");
                Log("PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--addons-test")){
                var root=Path.Combine(output,"addons-"+Guid.NewGuid().ToString("N"));
                var key=Guid.NewGuid().ToString("N");
                var demo=new Pack("Fabric 1.21.1","1.21.1",Instance(root,key),"",true,key,"fabric");
                cfg=new Pref{Folder=root,Nickname="Tester_81",Packs=[demo],Active=key};
                Directory.CreateDirectory(demo.Folder);
                var added=await ModInstaller.InstallAsync("P7dR8mSH","mod",demo.Version,demo.Kind,demo.Folder,new Progress<string>(),default);
                Log(added);
                var asset=ContentFiles.Read(demo.Folder).First(x=>x.path.EndsWith(added));
                var prefix=Path.Combine(root,asset.Digest+".resume");
                var modBytes=File.ReadAllBytes(Path.Combine(demo.Folder,"mods",added));
                File.WriteAllBytes(prefix,modBytes[..(modBytes.Length/2)]);
                bool used=false;
                await ContentFiles.FetchResumable(asset,Path.Combine(root,"resumed.jar"),root,pc=>{if(pc is 49 or 50)used=true;},default);
                if(!used||File.Exists(prefix)||!File.ReadAllBytes(Path.Combine(root,"resumed.jar")).SequenceEqual(modBytes))throw new Exception("Resume");
                Log("Partial PASS");
                Manage(demo);Click(added+" · Включён");Click("Отключить");
                Click(added+" · Выключен");Click("Включить");
                Log("Toggle PASS");
                await TestPacks(demo,Log);
                Manage(demo);Click(added+" · Включён");Click("Удалить");
                if(File.Exists(Path.Combine(demo.Folder,"mods",added)))throw new Exception("remove");
                Log("Addons PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--library-test")){
                var root=Path.Combine(output,"library-"+Guid.NewGuid().ToString("N"));
                cfg=new Pref{Folder=root,Nickname="Tester_81",MatchVersion=true};
                Go(3);await Shot("empty");
                Pack Add(string name,string kind,string mc){
                    var key=Guid.NewGuid().ToString("N");
                    var item=new Pack(name,mc,Instance(root,key),"",kind=="fabric",key,kind);
                    Directory.CreateDirectory(item.Folder);cfg.Packs.Add(item);return item;
                }
                var demo=Add("Fabric 1.21.1","fabric","1.21.1") with {Standalone=true};cfg.Packs[0]=demo;SelectPack(demo);
                Add("Forge 1.16.5","forge","1.16.5");Add("Vanilla 1.21.1","vanilla","1.21.1");
                Go(3);await Shot("packs");Go(1);await Until(()=>Locate("Fabric")!=null);Click("Fabric");
                var search=Elements<TextBox>(Page).First();search.Text="1.21.1";
                await Shot("versions");Click("Мои версии  (1)");await Shot("local90");Dismiss();Click("1.21.1 · Открыть");await Shot("manage");
                if(cfg.Packs.Count!=3||Busy)throw new Exception("duplicate");
                Click("Управление");await Shot("tools");Dismiss();
                Go(1);await Until(()=>Locate("Fabric")!=null);Click("Fabric");
                Elements<TextBox>(Page).First().Text="1.21.1";Click("Отдельная сборка 1.21.1");await Shot("editor");Click("Создать сборку");
                if(cfg.Packs.Count!=4)throw new Exception("separate");
                OpenVersion("1.21.1","fabric");await Shot("choose");Dismiss();
                StartPack("Классика");Click("Далее  /  Версия игры");await Until(()=>Locate("Бета")!=null);Click("Бета");Click("b1.7 · Выбрать");Click("Создать сборку");
                if(ActivePack?.Kind!="vanilla")throw new Exception("beta");
                SelectPack(demo);Go(2);await Until(()=>Locate("Добавить")!=null);await Shot("mods");
                Click("Готовые сборки");await Until(()=>Locate("Выбрать выпуск")!=null);await Shot("catalog");
                cfg.Theme=0;Go(3);await Shot("light");
                Go(3);
                var path=Path.Combine(root,"test.mrpack");
                using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)){
                    using var w=new StreamWriter(zip.CreateEntry("modrinth.index.json").Open());
                    w.Write(JsonSerializer.Serialize(new PackArchive.Index(1,"minecraft","Test","1",new(){{"minecraft","1.21.1"}},[])));
                }
                ConfirmImport(path,null);await Until(()=>Locate("Импортировать")!=null);Click("Импортировать");await Until(()=>!Busy);
                if(cfg.Packs.Count!=6)throw new Exception("import");
                Go(3);ConfirmImport(path,null);await Until(()=>Locate("Открыть сборку")!=null);
                Click("Открыть сборку");if(cfg.Packs.Count!=6)throw new Exception("reimport");
                NewInstance("1.21.1","vanilla");Click("Создать сборку");
                if(cfg.Packs.Count!=7 || ActivePack?.Name!="Vanilla 1.21.1 (2)")throw new Exception("Separate instance");
                Log("Library PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--geyser-test")){
                var root=Path.Combine(output,"test-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                var path=Path.Combine(root,"vanilla+.mrpack");
                var progress=new Progress<(string Text,double Percent)>();
                using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)){
                    void Add(string name,string value){using var w=new StreamWriter(zip.CreateEntry(name).Open());w.Write(value);}
                    Add("modrinth.index.json",JsonSerializer.Serialize(new PackArchive.Index(1,"minecraft","Vanilla+","1",
                        new(){{"minecraft","1.21.1"},{"fabric-loader","0.16.14"}},
                        [new ContentFile("config/Geyser-Fabric/cache/client_jar.hash",new(),[],50)])));
                    Add("overrides/config/Geyser-Fabric/cache/client_jar.hash","test");
                    Add("overrides/config/Geyser-Fabric/cache/client.jar","test");
                    Add("client-overrides/config/Geyser-Fabric/cache/nested/client.bin","test");
                    Add("overrides/config/Geyser-Fabric/config.yml","example: true");
                    Add("client-overrides/config/Geyser-Fabric/config.yml","example: client");
                }
                var result=await PackArchive.Import(path,root,progress,default);
                var dir=Path.Combine(result.Pack.Folder,"config","Geyser-Fabric");
                if(result.Count!=1||Directory.Exists(Path.Combine(dir,"cache"))||File.ReadAllText(Path.Combine(dir,"config.yml"))!="example: client")throw new Exception("Content mismatch");
                Log("Import PASS");
                foreach(var invalid in new[]{"config/Geyser-Fabric/cache/../../escape.txt","config/Geyser-Fabric/cache-other/client.jar","config/test.exe"}){
                    using(var zip=ZipFile.Open(path,ZipArchiveMode.Update))zip.CreateEntry("overrides/"+invalid);
                    try{await PackArchive.Import(path,root,progress,default);throw new Exception("Accepted "+invalid);}
                    catch(InvalidDataException){Log("Rejected "+invalid);}
                    using(var zip=ZipFile.Open(path,ZipArchiveMode.Update))zip.GetEntry("overrides/"+invalid)!.Delete();
                }
                Log("PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--skin-test")){
                var lib=Path.GetFullPath(Path.Combine(output,"../library"));
                var identity=Guid.NewGuid().ToString("N");
                var demo=new Pack("Проверка","26.4.1",Instance(lib,identity),"",true,identity,"fabric","0.20.1");
                Directory.CreateDirectory(demo.Folder);
                cfg=new Pref{Nickname="Pilot_81",Folder=lib,Packs=[demo],Active=identity};
                Go(8);Click("Библиотека");Click("В избранное");Click("Избранное");Click("Пилот");
                var data=await ElySkin("erickskrauch");
                RememberSkin("erickskrauch",data);Go(8);
                await Shot("ely");Click("Библиотека");await Shot("gallery");Click("erickskrauch");Click("В игру");await Shot("apply");Dismiss();
                var progress=new Progress<(string Text,double Percent)>();
                Log(demo.Folder);
                Log(await ApplySkin(demo,cfg.Nickname,data,false,progress,default));
                if(!ReadSkin(Path.Combine(demo.Folder,"CustomSkinLoader","LocalSkin","skins",cfg.Nickname+".png")).SequenceEqual(data))throw new Exception("PNG");
                Log(await ApplySkin(demo,cfg.Nickname,data,false,progress,default));
                Log("PASS");
                if(Environment.GetCommandLineArgs().Contains("--client")){
                    File.WriteAllText(Path.Combine(demo.Folder,"options.txt"),"fullscreen:false\noverrideWidth:854\noverrideHeight:480\n");
                    using var child=await GameEngine.LaunchOfflineAsync(lib,demo,cfg.Nickname,progress,default);
                    Log("PID "+child.Id);
                }
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--save-test")){
                cfg=new Pref { Nickname="Test_80",Folder=Path.Combine(output,"restart-"+Guid.NewGuid().ToString("N")),Skin=PilotSkin(),Slim=true,Outer=false };
                var testId=Guid.NewGuid().ToString("N");
                var testPack=new Pack("Restart","1.21.1",Instance(cfg.Folder,testId),"",true,testId);
                cfg.Packs.Add(testPack);SelectPack(testPack);
                Work("Test pause",async (_,ct)=>{await Task.Delay(30000,ct);return "";},ticket:new DownloadRecord(testId,"mod","Fabric API","P7dR8mSH"));
                await Task.Delay(250);
                Log("Closing with pending job");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--restore-test")){
                if(cfg.Nickname!="Test_80"||previewPixels==null||!previewPixels.SequenceEqual(PilotSkin())||!thinArms||outerLayer||cfg.Resume.Count!=1)
                    throw new Exception("Restart settings missing");
                Go(5);await Shot("resuming");Click("Fabric API · Продолжить");Click("Продолжить");await Until(()=>!Busy,80);
                if(cfg.Resume.Count!=0||finished.First().Failed||!Directory.EnumerateFiles(Path.Combine(ActivePack!.Folder,"mods"),"*.jar").Any())
                    throw new Exception("Restart download failed");
                Manage(ActivePack! with{ModLoader="forge",Fabric=false});Click("Управление");Click("Ещё · Открыть");await Shot("forge-tools");
                Log("Restart skin and queue PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--release89")){
                var root=Path.Combine(output,"release-"+Guid.NewGuid().ToString("N"));
                var key=Guid.NewGuid().ToString("N");
                var demo=new Pack("Дом у реки","1.12.2",Instance(root,key),"",false,key,"forge","14.23.5.2859");
                cfg=new Pref{Folder=root,Nickname="Tester_89"};
                Go(0);await Shot("first");
                cfg.Packs.Add(demo);SelectPack(demo);
                Directory.CreateDirectory(demo.Folder);
                Go(0);await Shot("home");
                Go(1);await Until(()=>Locate("Forge")!=null);Click("Forge");
                Elements<TextBox>(Page).First().Text="1.12.2";
                await Shot("forge89");NewInstance("1.12.2","forge");await Shot("new89");
                var builds=GameEngine.LoaderChoices("1.12.2","forge");
                Log("Forge releases "+builds.Length);
                Click("Все версии  ("+builds.Length+")");await Task.Delay(3200);await Shot("builds");
                Elements<TextBox>(popup!).First().Text="2847";Click("Выпуск 14.23.5.2847");
                Click("Создать сборку");if(ActivePack!.LoaderVersion!="14.23.5.2847")throw new Exception("pin");
                Manage(demo);await Shot("pack89");Click("Управление");await Shot("tools89");
                var qaWorld=Path.Combine(demo.Folder,"saves","Test");
                Directory.CreateDirectory(qaWorld);File.WriteAllText(Path.Combine(qaWorld,"level.dat"),"unchanged");
                await BackupBeforeChange(demo,new Progress<(string Text,double Percent)>(),default);
                if(!Directory.GetFiles(BackupDir(demo),"*.zip").Any())throw new Exception("backup");
                Click("Убрать сборку");Click("В архив");Click("Архив");Click(demo.Name+" · Вернуть");
                if(ActivePack!=demo||!File.Exists(Path.Combine(qaWorld,"level.dat")))throw new Exception("archive");
                Log("Archive PASS");Diagnostics(demo);await Shot("report");
                if(Report(demo,1).Contains(root)||Report(demo,1).Contains(cfg.Nickname))throw new Exception("private data");
                Dismiss();Go(8);Click("Библиотека");await Shot("closet");Dismiss();
                var ready=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Work("Проверка паузы",async (progress,ct)=>{
                    await ready.Task;await TransferMeter.Wait(ct);TransferMeter.Add(1024);
                    return "ran";
                },ticket:new DownloadRecord(key,"game",demo.Name));
                Go(5);Click("Пауза");ready.SetResult();await Task.Delay(220);if(!Busy)throw new Exception("pause");
                await Shot("pause");Click("Продолжить");await Until(()=>!Busy);Log("Pause PASS");
                var mod=await ModInstaller.InstallAsync("u6dRKJwZ","mod",demo.Version,"forge",demo.Folder,new Progress<string>(),default);
                Log("Legacy mod "+mod);
                Go(2);await Until(()=>Locate("Добавить")!=null||Locate("В сборке")!=null);
                await Shot("catalog89");ProjectGallery("1eAoo2KR","Галерея");await Task.Delay(3200);await Shot("gallery89");Dismiss();
                var choices=await ModInstaller.Choices("LOpKHB2A","1.21.1","fabric",default);
                var waystone=choices.First(x=>x.RequiredProjects.Length>0);
                DependencySummary(demo,"LOpKHB2A","Waystones",[],choices,waystone);
                await Until(()=>Elements<TextBlock>(popup!).Any(x=>x.Text.Contains("Balm")),12);
                await Shot("dependencies");Dismiss();
                Go(4);Click("О 8to1");await Shot("about");Dismiss();
                foreach(double dpi in new[]{1.25,1.50}){
                    Width=1152/dpi;Height=648/dpi;
                    Go(3);await Task.Delay(150);Root.UpdateLayout();
                    if(Math.Abs(Root.ActualWidth-1152)>2||Math.Abs(Root.ActualHeight-648)>2)throw new Exception("Viewbox");
                    Log("Viewbox "+dpi+" OK");
                }
                Log("QA PASS");return;
            }
            if(Environment.GetCommandLineArgs().Contains("--forge89")){
                var args=Environment.GetCommandLineArgs();
                var root=Path.GetFullPath(Path.Combine(output,"../../qa085/library"));
                var mc=args[Array.IndexOf(args,"--forge89")+1];
                var build=args[Array.IndexOf(args,"--forge89")+2];
                var key=Guid.NewGuid().ToString("N");
                var demo=new Pack("Test",mc,Instance(root,key),"",false,key,"forge",build);
                Directory.CreateDirectory(demo.Folder);
                Log(demo.Folder);
                if(args.Contains("--jei"))Log(await ModInstaller.InstallAsync("u6dRKJwZ","mod",demo.Version,"forge",demo.Folder,new Progress<string>(),default));
                var progress=new Progress<(string Text,double Percent)>(x=>{if(x.Percent<7||x.Percent>68)Log(x.Text);});
                if(args.Contains("--play")){
                    File.WriteAllText(Path.Combine(demo.Folder,"options.txt"),"fullscreen:false\noverrideWidth:854\noverrideHeight:480\n");
                    using var proc=await GameEngine.LaunchOfflineAsync(root,demo,"Pilot_81",progress,default);
                    Log("PID "+proc.Id);
                }else await GameEngine.InstallAsync(root,demo,progress,default);
                Log("Installed "+Installed(demo));return;
            }
            if(Environment.GetCommandLineArgs().Contains("--loaders")){
                await TestLoaders(Log);Log("LOADERS PASS");return;
            }
            cfg = new Pref { Theme=3,Sky="Закат",Season="Осень",Folder=System.IO.Path.Combine(output,"qa-"+Guid.NewGuid().ToString("N")) };
            cfg.Tone=4;
            if(Wave(true).Length<10000)throw new Exception("sound");
            Go(0);LocalProfile(true);await Shot("welcome");
            Click("Продолжить");if(popup==null)throw new Exception("Blank nickname");
            Elements<TextBox>(popup).First().Text="Лис_81";
            Click("Экономный режим");Click("Продолжить");
            if(!cfg.Lite || cfg.Nickname!="Лис_81")throw new Exception("Profile");
            Click("Изменить ник");Elements<TextBox>(popup!).First().Text="Fox_81";Click("Сохранить");
            if(JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Nickname!="Fox_81")throw new Exception("Nickname persistence");
            cfg.Lite=false;Go(0);await Shot("home");
            Click("Скины");await Shot("skin");
            Directory.CreateDirectory(cfg.Folder);
            var filePng=Path.Combine(cfg.Folder,"pilot.png");
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,PilotSkin(),256)));
            using(var dst=File.Create(filePng))png.Save(dst);
            previewPixels=ReadSkin(filePng);
            if(!previewPixels.SequenceEqual(PilotSkin()))throw new Exception("Skin pixel mismatch");
            Click("Тонкие");Click("Второй слой  /  Вкл");Click("Анфас");
            if(!thinArms||outerLayer||skinAngle!=0)throw new Exception("Skin controls");
            var savedSkin=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!;
            if(savedSkin.Skin==null||!savedSkin.Skin.SequenceEqual(PilotSkin())||!savedSkin.Slim||savedSkin.Outer)throw new Exception("Skin persistence");
            Log("Skin persistence PASS");
            Click("Сбросить");Go(0);
            var logs=Directory.CreateDirectory(Path.Combine(cfg.Folder,"logs"));
            File.WriteAllText(Path.Combine(logs.FullName,"latest.log"),"java.lang.OutOfMemoryError: Java heap space");
            var hint=ExitHint(new Pack("Test","1.21.1",cfg.Folder,""),DateTime.UtcNow.AddSeconds(-10));
            if(!hint.Contains("ОЗУ"))throw new Exception("Exit hint");
            Log("Local PNG and exit hints OK");
            Cursor QueryPointer(UIElement target)
            {
                var request = new QueryCursorEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    { RoutedEvent = Mouse.QueryCursorEvent };
                target.RaiseEvent(request);
                return request.Cursor;
            }
            var pointer = QueryPointer(Page);
            if (pointer == null || pointer == Cursors.Arrow || pointer == Cursors.Hand ||
                pointer == QueryPointer(Locate("Выбрать версию")!))
                throw new Exception("Cursor mismatch");
            WorldOptions();
            await Shot("landscape");
            if (Elements<TextBlock>(popup!).Any(t => t.Text is "Курсор" or "Пиксельный" or "Системный"))
                throw new Exception("Unexpected cursor controls");
            Dismiss();
            Go(3);
            Edit(new Pack("Test", "1.21.1", "", ""));
            await Task.Delay(100);
            Root.UpdateLayout();
            if (QueryPointer(Elements<TextBox>(Page).First()) != Cursors.IBeam)
                throw new Exception("Text cursor mismatch");
            Log("Compact cursor PASS");
            Go(0);
            if (Environment.GetCommandLineArgs().Contains("--cursor-test")) return;
            ChooseMode(true);await Shot("modes");
            if(Locate("Официальный лаунчер")?.IsEnabled != false || Locate("Через 8to1")?.IsEnabled != true)throw new Exception("Mode availability");
            Click("Запомнить выбор");Click("Через 8to1");
            var id=Guid.NewGuid().ToString("N");
            var p=new Pack("Лисья долина","1.21.1",Instance(cfg.Folder,id),"-Xmx3G",true,id);
            cfg.Packs.Add(p);SelectPack(p);
            var world=System.IO.Path.Combine(p.Folder,"saves","Лес");
            Directory.CreateDirectory(world);
            File.WriteAllText(System.IO.Path.Combine(world,"level.dat"),"sample");
            File.WriteAllText(System.IO.Path.Combine(world,"session.lock"),"sample");
            cfg.Theme=4;
            try { await FetchVersions(); }catch(System.Net.Http.HttpRequestException){}
            if (Environment.GetCommandLineArgs().Contains("--version-test"))
            {
                if(versions.Count==0)throw new Exception("Missing Mojang manifest");
                var old=versions.Where(v=>v.type is "old_alpha" or "old_beta").ToList();
                if(old.Count==0)throw new Exception("Empty historical catalog");
                foreach(var v in old)
                {
                    if(!GameEngine.IsHistorical(v.id) || !GameEngine.Supports(v.id,"vanilla") ||
                        new[]{"fabric","forge","neoforge"}.Any(k=>GameEngine.Supports(v.id,k)))
                        throw new Exception("Wrong loader for "+v.id);
                }
                if(versions.Any(v=>v.type is "release" or "snapshot" && GameEngine.IsHistorical(v.id)))
                    throw new Exception("Modern version misclassified");
                Log($"Historical Vanilla only: {old.Count} of {versions.Count} versions");
                foreach(var (version,expected) in new[]{("1.13.2",false),("1.14",true),("1.21.1",true),("26.4.1",true),("26.4.1-rc-2",true),("12w01a",false)})
                    if(GameEngine.Supports(version,"fabric")!=expected)throw new Exception("Fabric: "+version);
                if((p with {ModLoader="vanilla"}).Kind!="vanilla" || (p with {ModLoader="fabric",Fabric=false}).Kind!="fabric")
                    throw new Exception("Loader field precedence");
                StartPack("Классика");Click("Далее  /  Версия игры");await Until(()=>Locate("Бета")!=null);Click("Бета");Click("b1.7 · Выбрать");
                if(Locate("Vanilla")==null||Locate("Fabric")!=null||Locate("Forge")!=null||Locate("NeoForge")!=null)
                    throw new Exception("Unexpected beta option");
                await Shot("beta-editor");
                Click("Создать сборку");
                var beta=ActivePack!;
                if(beta.Kind!="vanilla"||beta.Fabric||beta.Version!="b1.7"||Locate("Моды")!=null)
                    throw new Exception("Invalid beta profile");
                await Shot("beta-profile");
                var index=cfg.Packs.IndexOf(beta);
                cfg.Packs[index]=beta with {Name="Мой мир",Fabric=true,ModLoader="fabric",LoaderVersion="0.16.14"};
                PrepareProfiles();
                if(ActivePack is not {Kind:"vanilla",Name:"Мой мир",Fabric:false,LoaderVersion:""}||ActivePack.Folder!=beta.Folder)
                    throw new Exception("Migration failed");
                var bad=Path.Combine(cfg.Folder,"bad-beta.mrpack");
                using(var archive=ZipFile.Open(bad,ZipArchiveMode.Create))
                using(var writer=new StreamWriter(archive.CreateEntry("modrinth.index.json").Open()))
                    writer.Write("""{"formatVersion":1,"game":"minecraft","name":"Beta","versionId":"1","dependencies":{"minecraft":"b1.7","fabric-loader":"0.16.14"},"files":[]}""");
                var reporter=new Progress<(string Text,double Percent)>();
                try{await PackArchive.Import(bad,cfg.Folder,reporter,default);throw new Exception("Invalid beta pack accepted");}
                catch(InvalidDataException ex) when(ex.Message.Contains("b1.7")){Log("Invalid beta pack rejected");}
                try{await GameEngine.InstallAsync(cfg.Folder,beta with {ModLoader="fabric",Fabric=true},reporter,default);throw new Exception("Fabric beta accepted");}
                catch(InvalidDataException ex) when(ex.Message.Contains("загрузчиком")){Log("Fabric beta blocked before installation");}
                if(Environment.GetCommandLineArgs().Contains("--install-beta"))
                {
                    await GameEngine.InstallAsync(cfg.Folder,beta,reporter,default);
                    if(!Installed(beta)||Directory.Exists(Path.Combine(beta.Folder,"mods"))||File.Exists(Path.Combine(beta.Folder,".8to1-fabric.json")))
                        throw new Exception("Beta installation did not match Vanilla");
                    Log("Vanilla b1.7 installation OK");
                }
                cfg.Packs.RemoveAt(index);SelectPack(p);
                Go(1);Click("Релизы");
                Elements<TextBox>(Page).First().Text="26.4.1";
                Click("26.4.1 · Установить");
                if(Elements<TextBox>(Page).First().Text!="Vanilla 26.4.1")throw new Exception("Wrong default loader");
                Click("Fabric");
                if(Elements<TextBox>(Page).First().Text!="Fabric 26.4.1")throw new Exception("Fabric selection");
                Log("Version controls PASS");
                Go(1);Click("Forge");await Shot("forge-filter");
                NewInstance("26.4.1","forge");await Shot("forge-editor");
                Click("NeoForge");await Shot("neo-editor");
                Click("Создать сборку");
                if(ActivePack!.Kind!="neoforge" || !ActivePack.LoaderVersion.StartsWith("26.4.1."))throw new Exception("NeoForge selection");
                var testForge=new Pack("Forge 26.4.1","26.4.1",cfg.Folder,"",false,Guid.NewGuid().ToString("N"),"forge");
                cfg.Packs.Add(testForge);
                ChooseMod("u6dRKJwZ","Just Enough Items",[]);
                await Until(()=>Locate("Forge 26.4.1 · Нет файла для Forge 26.4.1")!=null && Locate("NeoForge 26.4.1 · Выбрать файл")!=null,20);
                await Shot("mod-target");
                Click("NeoForge 26.4.1 · Выбрать файл");await Shot("mod-files");Dismiss();
                cfg.Packs.Remove(testForge);cfg.Packs.Remove(ActivePack!);SelectPack(p);
            }
            Go(0);await Shot("sunset");
            Click("Свернуть меню");
            cfg.Season="Зима";cfg.Sky="Ночь";cfg.Weather="Снег";Go(0);await Shot("night");
            cfg.Season="Весна";cfg.Sky="День";cfg.Weather="Дождь";cfg.Theme=0;cfg.Compact=false;Go(0);await Shot("day");
            WorldOptions();await Shot("weather");Dismiss();
            Go(4);await Shot("settings");
            cfg.Theme=4;Go(3);await Shot("packs");Edit(new Pack("Java 1.21.1","1.21.1",cfg.Folder,""));
            Click("NeoForge");await Shot("new-loader");Manage(p);await Shot("profile");
            Click("Оптимизация");await Shot("performance");Dismiss();
            var options=Path.Combine(p.Folder,"options.txt");
            File.WriteAllText(options,"renderDistance:23\ncustom:1\n");
            var tuned=Adjust(p,6,2,false);
            if(!File.ReadAllText(options).Contains("renderDistance:6"))throw new Exception("Performance");
            var original=Adjust(tuned,6,2,true);
            if(original.Args!=p.Args||!File.ReadAllText(options).Contains("renderDistance:23")||!File.ReadAllText(options).Contains("custom:1"))throw new Exception("Revert");
            Log("Performance restore OK");
            Click("Управление");Click("Настроить · Открыть");await Shot("edit");Click("Сохранить");
            Click("Управление");Click("Диагностика · Открыть");await Shot("diagnostics");Click("Закрыть");
            Click("Управление");Click("Копии миров · Открыть");Click("Создать ZIP");await Until(()=>!Busy);
            using(var zip=System.IO.Compression.ZipFile.OpenRead(Directory.GetFiles(BackupDir(p),"*.zip").Single()))
                if(zip.Entries.Single().FullName!="Лес/level.dat")throw new Exception("ZIP content");
            var snapshot=Directory.GetFiles(BackupDir(p),"*.zip").Single();
            File.WriteAllText(Path.Combine(world,"level.dat"),"unchanged");
            await RestoreWorlds(p,snapshot,new Progress<(string Text,double Percent)>(),default);
            var copies=Directory.GetDirectories(Path.Combine(p.Folder,"saves"));
            if(copies.Length!=2||File.ReadAllText(Path.Combine(world,"level.dat"))!="unchanged"||
               File.ReadAllText(Path.Combine(copies.Single(w=>w!=world),"level.dat"))!="sample")throw new Exception("Restore error");
            Log("ZIP and restore verified");
            Work("Отмена",async (pr,ct)=>{pr.Report(("Проверка отмены",37));await Task.Delay(15000,ct);return "";});
            Work("Следующая задача",(_,_)=>Task.FromResult("Проверка пройдена"));
            await Shot("queue");Click("Отменить");await Until(()=>!Busy);
            if(finished[0].State!="Готово"||finished[1].State!="Отменено")throw new Exception("queue");
            await Shot("downloads");
            StartTracking(p);await Task.Delay(1100);TrackTime(true,0);
            Go(7);await Shot("stats");
            var project=JsonSerializer.Deserialize<JsonElement>("""{"title":"Test mod","project_type":"mod","description":"Example","author":"Test","slug":"test","project_id":"test","downloads":12,"versions":["1.21.1"]}""");
            cfg.Stars.Add("test",project);Save();
            var restored=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!;
            if(restored.History[id].Seconds<1||restored.Stars.Count!=1||!restored.Remember||restored.Sky!="День")throw new Exception("prefs");
            Go(6);await Shot("favorites");Click("Убрать из избранного");
            if(cfg.Stars.Count>0)throw new Exception("star");
            Go(2);await Task.Delay(2000);await Shot("catalog");
            if(Locate("В избранное")!=null){Click("В избранное");Go(6);await Shot("saved");}
            if(Environment.GetCommandLineArgs().Contains("--mod-test")){
                InstallAddon(p,"P7dR8mSH","Fabric API","mod",p.Folder);
                await Until(()=>!Busy,80);
                Log(finished.First().Detail);
                if(finished.First().Failed || !cfg.Projects[p.Id].Contains("P7dR8mSH"))throw new Exception("Mod install");
                Manage(p);Click("Проверить");await Until(()=>!Busy,60);
                Log(finished.First().Detail);
                if(finished.First().Failed || !finished.First().Detail.Contains("1 из 1"))throw new Exception("Updates");
                await Shot("updates");
                Manage(p);Click("Управление");Click("Ещё · Открыть");await Shot("tools");Click("Закат");await Shot("covers");
                if(cfg.Covers.GetValueOrDefault(p.Id)!="Закат")throw new Exception("Cover");
                var clone=await CopyProfile(p,default);
                if(Directory.Exists(Path.Combine(clone.Folder,"saves")))throw new Exception("World copied");
                var mod=Directory.GetFiles(Path.Combine(clone.Folder,"mods"),"*.jar").Single();
                File.Copy(mod,Path.Combine(clone.Folder,"mods","duplicate.jar"));
                if(!AuditMods(clone).Contains("Дубликат"))throw new Exception("Missing duplicate");
                ArchiveMod(clone,Path.Combine(clone.Folder,"mods","duplicate.jar"));
                Manage(clone);
                Click(Path.GetFileName(mod)+" · Включён");Click("Отключить");
                Click(Path.GetFileName(mod)+" · Выключен");Click("Удалить");
                if(File.Exists(mod+".disabled")||File.Exists(mod)||Directory.GetFiles(Path.Combine(clone.Folder,".8to1-removed"),"*",SearchOption.AllDirectories).Length!=2)throw new Exception("Archive mod");
                Log("Copy, duplicate detection, disable and remove PASS");
                cfg.Resume.Add(new(p.Id,"mod","Fabric API","P7dR8mSH"));Save();
                cfg.Resume=JsonSerializer.Deserialize<Pref>(File.ReadAllText(file))!.Resume;
                Go(5);Click("Fabric API · Продолжить");Click("Продолжить");await Until(()=>!Busy,80);
                if(cfg.Resume.Count!=0||finished.First().Failed)throw new Exception("Resume");
                Log("Queue restore PASS");
                var ids=await ModInstaller.Batch(clone,["P7dR8mSH","u6dRKJwZ"],new Progress<string>(),default);
                if(!ids.Contains("P7dR8mSH")||!ids.Contains("u6dRKJwZ"))throw new Exception("Batch");
                Log("Batch PASS");
                await TestPacks(p,Log);
            }
            Log("PASS");
        }catch(Exception e){Log(e.ToString());}
        finally{Close();}
    }
}
#endif
