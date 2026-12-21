using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

public partial class MainWindow
{
    void About8to1(bool updates=false)
    {
        var asm=typeof(MainWindow).Assembly;
        var repo=asm.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a=>a.Key=="ReleaseRepository")?.Value??"falarn69/8to1-releases";
        var version=asm.GetName().Version!;
        var body=Dialog((updates?"Обновления   /   ":"8to1   /   ")+version.ToString(3),760);
        if(!updates){
        body.Children.Add(Explain("Лаунчер Minecraft Java Edition для Windows. Независимый проект. В комплект не входят файлы игры."));
        body.Children.Add(Gap(Explain("При ошибке открой сборку → Управление → Диагностика → Отчёт. В файле нет ника, путей и переписки."),0,16));
        }
        if(repo==null||!Regex.IsMatch(repo,@"\A[A-Za-z0-9-]+/[A-Za-z0-9][A-Za-z0-9_.-]*\z"))
        {
            body.Children.Add(Gap(Explain("Канал обновлений не подключён. Для обновления закрой 8to1 и запусти новый MSI от автора. Миры хранятся отдельно."),0,16));
            body.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,20));
            return;
        }
        var status=Explain("Обновления с github.com/"+repo);
        body.Children.Add(Gap(status,0,15));
        var links=Line();
        var check=ActionButton("Проверить обновления",()=>{},true);
        string? download=null;
        check.Click+=async (_,_)=>{
            if(download!=null){Open(download);return;}
            check.IsEnabled=false;
            try{
                status.Text="Проверяем выпуски…";
                using var json=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/"+repo+"/releases?per_page=20"));
                var best=new Version(version.ToString(3));
                foreach(var item in json.RootElement.EnumerateArray()){
                    var tag=item.GetProperty("tag_name").GetString();
                    if(item.GetProperty("draft").GetBoolean()||tag==null||!Regex.IsMatch(tag,@"^v[0-9]+\.[0-9]+\.[0-9]+$")||!Version.TryParse(tag[1..],out var next)||next<=best)continue;
                    var name="8to1-Setup-"+next+"-x64.msi";
                    if(!item.GetProperty("assets").EnumerateArray().Any(a=>a.GetProperty("name").GetString()==name))continue;
                    download="https://github.com/"+repo+"/releases/download/"+tag+"/"+name;
                    best=next;
                }
                status.Text=download==null?"Обновлений нет.":"Доступна версия "+best+". Скачай MSI через браузер, закрой игру и 8to1 и открой файл. Удалять прежнюю версию не нужно.";
                if(download!=null)check.Content=Text("Скачать "+best,16,onAccent);
            }catch{
                try{
                    var feed=System.Xml.Linq.XDocument.Parse(await http.GetStringAsync("https://github.com/"+repo+"/releases.atom"));
                    System.Xml.Linq.XNamespace ns="http://www.w3.org/2005/Atom";
                    var latest=new Version(version.ToString(3));
                    foreach(var entry in feed.Descendants(ns+"entry")){
                        var tag=entry.Element(ns+"id")?.Value.Split('/').Last();
                        if(tag==null||!Regex.IsMatch(tag,@"^v[0-9]+\.[0-9]+\.[0-9]+$")||!Version.TryParse(tag[1..],out var v)||v<=latest)continue;
                        var url="https://github.com/"+repo+"/releases/download/"+tag+"/8to1-Setup-"+v+"-x64.msi";
                        using var request=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Head,url);
                        using var response=await http.SendAsync(request);
                        if(!response.IsSuccessStatusCode)continue;
                        latest=v;download=url;break;
                    }
                    status.Text=download==null?"Свежих установщиков в ленте нет.":"Доступна версия "+latest+". Скачай MSI, закрой 8to1 и открой файл.";
                    if(download!=null)check.Content=Text("Скачать "+latest,16,onAccent);
                }catch{status.Text="Не удалось проверить версии. Открой «Выпуски».";}
            }
            finally{check.IsEnabled=true;}
        };
        links.Children.Add(check);
        links.Children.Add(Gap(ActionButton("Выпуски",()=>Open("https://github.com/"+repo+"/releases")),8));
        links.Children.Add(Gap(ActionButton("Помощь",()=>Open("https://github.com/"+repo+"/issues")),8));
        body.Children.Add(Gap(links,0,15));
        if(updates)check.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    }
}
