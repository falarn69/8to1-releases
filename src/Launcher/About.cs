using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

public partial class MainWindow
{
    void About8to1()
    {
        var asm=typeof(MainWindow).Assembly;
        var repo=asm.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a=>a.Key=="ReleaseRepository")?.Value;
        var version=asm.GetName().Version!;
        var body=Dialog("8to1   /   "+version.ToString(3),720);
        body.Children.Add(Explain("Лаунчер Minecraft Java Edition для Windows. Независимый проект. В комплект не входят файлы игры."));
        body.Children.Add(Gap(Explain("При ошибке открой сборку → Управление → Диагностика → Отчёт. В файле нет ника, путей и переписки."),0,16));
        if(repo==null||!Regex.IsMatch(repo,@"\A[A-Za-z0-9-]+/[A-Za-z0-9][A-Za-z0-9_.-]*\z"))
        {
            body.Children.Add(Gap(Explain("Канал обновлений не подключён. Для обновления закрой 8to1 и запусти новый MSI от автора. Миры хранятся отдельно."),0,16));
            body.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,20));
            return;
        }
        var status=Explain("Обновления с github.com/"+repo);
        body.Children.Add(Gap(status,0,15));
        var links=Line();
        links.Children.Add(ActionButton("Проверить обновления",async ()=>{
            status.Text="Проверяем последний выпуск…";
            try
            {
                using var json=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/"+repo+"/releases/latest"));
                var tag=json.RootElement.GetProperty("tag_name").ToString().TrimStart('v');
                status.Text=Version.TryParse(tag,out var next)&&next.Build>=0
                    ?next>version?"Доступна версия "+next+". Открой выпуски и скачай MSI.":"Обновлений нет."
                    :"Не удалось определить номер версии.";
            }
            catch(Exception){status.Text="Не удалось проверить версии. Открой страницу выпусков.";}
        },true));
        links.Children.Add(Gap(ActionButton("Выпуски",()=>Open("https://github.com/"+repo+"/releases")),8));
        links.Children.Add(Gap(ActionButton("Помощь",()=>Open("https://github.com/"+repo+"/issues")),8));
        body.Children.Add(Gap(links,0,15));
    }
}
