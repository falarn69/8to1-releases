using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

public partial class MainWindow
{
    sealed record LauncherRelease(Version Version,string Url);
    async Task<LauncherRelease?> FindRelease(CancellationToken token)
    {
        var asm=typeof(MainWindow).Assembly;
        var repo=ReleaseRepository();
        if(!Regex.IsMatch(repo,@"\A[A-Za-z0-9-]+/[A-Za-z0-9][A-Za-z0-9_.-]*\z"))return null;
        Version best=new(asm.GetName().Version!.ToString(3));
        LauncherRelease? result=null;
        Version? Candidate(string? tag)=>tag!=null&&Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\.[0-9]+\z")&&Version.TryParse(tag[1..],out var ver)&&ver>best?ver:null;
        string Asset(Version v)=>"8to1-Setup-"+v+"-x64.msi";
        string Url(Version v)=>"https://github.com/"+repo+"/releases/download/v"+v+"/"+Asset(v);
        try{
            using var json=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/"+repo+"/releases?per_page=20",token));
            foreach(var item in json.RootElement.EnumerateArray()){
                if(item.GetProperty("draft").GetBoolean()||Candidate(item.GetProperty("tag_name").GetString()) is not Version v)continue;
                if(!item.GetProperty("assets").EnumerateArray().Any(a=>a.GetProperty("name").GetString()==Asset(v)&&a.GetProperty("state").GetString()=="uploaded"))continue;
                best=v;result=new(v,Url(v));
            }
        }catch when(!token.IsCancellationRequested){
            var feed=System.Xml.Linq.XDocument.Parse(await http.GetStringAsync("https://github.com/"+repo+"/releases.atom",token));
            System.Xml.Linq.XNamespace ns="http://www.w3.org/2005/Atom";
            foreach(var entry in feed.Descendants(ns+"entry")){
                if(Candidate(entry.Element(ns+"id")?.Value.Split('/').Last()) is not Version v)continue;
                using var request=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Head,Url(v));
                using var response=await http.SendAsync(request,token);
                if(response.IsSuccessStatusCode){best=v;result=new(v,Url(v));}
            }
        }
        return result;
    }

    async void BeforePlay(Action play)
    {
        var d=Dialog("Запуск игры",660);
        var owner=popup;
        using var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var state=Explain("Проверяем обновления лаунчера…",ink);
        d.Children.Add(state);
        void Continue(){
            if(popup!=owner)return;
            Dismiss();
            if(IsLoaded&&!waitingClose&&!running&&!Busy)play();
        }
        var buttons=Line(ActionButton("Играть сразу",Continue),Gap(ActionButton("Отмена",Dismiss),8));
        d.Children.Add(Gap(buttons,0,20));
        LauncherRelease? latest;
        try{latest=await FindRelease(cancel.Token).WaitAsync(cancel.Token);}
        catch{Continue();return;}
        if(popup!=owner||!IsLoaded||waitingClose)return;
        if(latest==null){Continue();return;}
        FoxParcel();
        state.Text="Доступна 8to1 "+latest.Version+". Для обновления скачай MSI, закрой лаунчер и открой установщик.";
        buttons.Children.Clear();
        buttons.Children.Add(ActionButton("Скачать "+latest.Version,()=>{Dismiss();Open(latest.Url);},true));
        buttons.Children.Add(Gap(ActionButton("Играть сейчас",Continue),8));
        buttons.Children.Add(Gap(ActionButton("Отмена",Dismiss),8));
    }

    static string ReleaseRepository() => typeof(MainWindow).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "ReleaseRepository")?.Value ?? "falarn69/8to1-releases";

    void Feedback()
    {
        var body = Dialog("Обратная связь", 700);
        var repo = ReleaseRepository();
        if (Regex.IsMatch(repo, @"\A[A-Za-z0-9-]+/[A-Za-z0-9][A-Za-z0-9_.-]*\z"))
        {
            body.Children.Add(Explain("Выбери тему. В браузере откроется GitHub. Чтобы написать, войди в аккаунт GitHub."));
            void Link(string title, string path)
            {
                var button = ActionButton(title, () => Open($"https://github.com/{repo}/{path}"));
                body.Children.Add(Gap(button, 0, 8));
            }
            Link("Сообщить об ошибке", "issues/new?template=bug.yml");
            Link("Предложить функцию", "issues/new?template=idea.yml");
            Link("Задать вопрос", "issues/new?template=question.yml");
            Link("Обсуждения сообщества", "discussions");
            body.Children.Add(Gap(Explain("Сообщения видны всем. Убери личные данные со снимков. Не публикуй пароли, коды входа и полные журналы."), 0, 14));
        }
        else body.Children.Add(Explain("Для этой сборки не указан репозиторий GitHub."));
        body.Children.Add(Gap(ActionButton("Закрыть", Dismiss), 0, 16));
    }

    void About8to1(bool updates=false)
    {
        var asm=typeof(MainWindow).Assembly;
        var repo=ReleaseRepository();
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
                using var token=new CancellationTokenSource(TimeSpan.FromSeconds(15));
                var found=await FindRelease(token.Token);
                download=found?.Url;
                status.Text=found==null?"Обновлений нет.":"Доступна версия "+found.Version+". Скачай MSI, закрой 8to1 и открой файл.";
                if(found!=null){FoxParcel();check.Content=Text("Скачать "+found.Version,16,onAccent);}
            }catch{status.Text="Не удалось проверить версии. Открой «Выпуски».";}
            finally{check.IsEnabled=true;}
        };
        links.Children.Add(check);
        links.Children.Add(Gap(ActionButton("Выпуски",()=>Open("https://github.com/"+repo+"/releases")),8));
        links.Children.Add(Gap(ActionButton("Помощь",Feedback),8));
        links.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
        body.Children.Add(Gap(links,0,15));
        if(updates)check.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    }
}
