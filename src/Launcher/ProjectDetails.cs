using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Text.Json;
using System.IO;
namespace LauncherLab;

public partial class MainWindow
{
    async void DependencySummary(Pack p,string project,string title,string[] known,ModInstaller.ModChoice[] choices,ModInstaller.ModChoice choice)
    {
        var body=Dialog("Зависимости мода",740);var owner=popup;
        body.Children.Add(Explain(title+"   /   "+Loader(p)+" "+p.Version+"\nОбязательных зависимостей  "+choice.Required+". Недостающие файлы загрузятся вместе с модом."));
        var list=List(body,235);
        body.Children.Add(Gap(Line(ActionButton("Установить",()=>InstallAddon(p,project,title,"mod",p.Folder,choice.Id),true),
            Gap(ActionButton("Назад",()=>ModFiles(p,project,title,known,choices)),10)),0,15));
        list.Children.Add(Text("Получаем названия…",15,muted));
        try
        {
            if(choice.RequiredProjects.Length==0)throw new InvalidDataException();
            var ids=Uri.EscapeDataString(JsonSerializer.Serialize(choice.RequiredProjects.Take(50)));
            using var json=JsonDocument.Parse(await http.GetStringAsync("https://api.modrinth.com/v2/projects?ids="+ids));
            if(owner!=popup)return;
            list.Children.Clear();
            foreach(var entry in json.RootElement.EnumerateArray())
                list.Children.Add(Gap(Text(entry.GetProperty("title").ToString(),17),0,12));
            if(list.Children.Count<choice.Required)list.Children.Add(Gap(Explain("Остальные зависимости определяются по версии файла."),0,12));
        }
        catch(Exception){list.Children.Clear();list.Children.Add(Explain("Названия недоступны. Установщик проверит зависимости перед записью файлов."));}
    }

    async void ProjectGallery(string key,string title)
    {
        var body=Dialog("Галерея проекта",830);
        var owner=popup;
        var caption=Text(title,16,muted);
        body.Children.Add(caption);
        var photo=new Image{Height=315,Stretch=System.Windows.Media.Stretch.Uniform};
        var status=Text("Загружаем изображения…",16,muted);
        var grid=new Grid{Height=320};grid.Children.Add(photo);grid.Children.Add(status);body.Children.Add(grid);
        var controls=Line();body.Children.Add(Gap(controls,0,10));
        using var lifetime=new CancellationTokenSource();
        try
        {
            using var json=JsonDocument.Parse(await http.GetStringAsync("https://api.modrinth.com/v2/project/"+Uri.EscapeDataString(key),lifetime.Token));
            if(owner!=popup)return;
            var urls=json.RootElement.GetProperty("gallery").EnumerateArray().Select(i=>i.GetProperty("url").ToString())
                .Where(x=>Uri.TryCreate(x,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.Host=="cdn.modrinth.com"&&u.IsDefaultPort&&u.UserInfo=="").Take(32).ToArray();
            if(urls.Length==0){status.Text="Автор не добавил изображения.";return;}
            int page=0,request=0;
            async void Show(int index)
            {
                page=index;int seq=++request;
                photo.Source=null;status.Text="Загрузка…";
                caption.Text=(index+1)+" / "+urls.Length+"    "+title;
                try
                {
                    using var response=await ContentFiles.Client.GetAsync(urls[index],System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();
                    await response.Content.LoadIntoBufferAsync(8*1024*1024);
                    using var input=new MemoryStream(await response.Content.ReadAsByteArrayAsync());
                    if(owner!=popup||request!=seq)return;
                    var image=new BitmapImage();image.BeginInit();image.StreamSource=input;image.CacheOption=BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth=960;image.EndInit();image.Freeze();
                    photo.Source=image;status.Text="";
                }
                catch(Exception){if(seq==request)status.Text="Не удалось показать это изображение.";}
            }
            if(urls.Length>1)
            {
                controls.Children.Add(ActionButton("Назад",()=>Show((page+urls.Length-1)%urls.Length)));
                controls.Children.Add(Gap(ActionButton("Далее",()=>Show((page+1)%urls.Length)),8));
            }
            controls.Children.Add(Gap(ActionButton("Закрыть",Dismiss),8));
            Show(0);
        }
        catch(Exception){status.Text="Галерея временно недоступна.";}
    }
}
