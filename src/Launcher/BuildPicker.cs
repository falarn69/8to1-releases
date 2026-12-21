using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
using System.Net.Http;
namespace LauncherLab;

public partial class MainWindow
{
    readonly Dictionary<string,Dictionary<string,string>> forgeDates=new();
    async void PickLoader(string mc,string kind,string selected,Action<string> choose)
    {
        var builds=GameEngine.LoaderChoices(mc,kind);
        var dialog=Dialog(LoaderName(kind)+"   /   Minecraft "+mc,790);
        var owner=popup;
        var query=Field("","Поиск по номеру загрузчика");query.Width=320;
        var count=Text("",15,muted);
        dialog.Children.Add(Line(Text("Поиск",16,muted),Gap(query,14,0,20),count));
        dialog.Children.Add(Gap(Text("Нажми на выпуск для выбора версии.",15,muted),0,11,0,10));
        var list=List(dialog,320);
        var dates=forgeDates.GetValueOrDefault(mc);
        void Draw()
        {
            list.Children.Clear();(list.Parent as ScrollViewer)?.ScrollToTop();
            var matches=builds.Where(b=>b.Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            count.Text="Версий  "+matches.Length+" из "+builds.Length;
            int offset=0;
            void Append()
            {
                if(offset>0)list.Children.RemoveAt(list.Children.Count-1);
                foreach(var b in matches.Skip(offset).Take(40))
                {
                    var number=b.Split('-')[0];
                    var recommended=kind=="forge" && GameEngine.Recommended(mc)==number;
                    var latest=kind=="forge"?GameEngine.Latest(mc)==number:b==builds[0];
                    var role=recommended?"Рекомендуемая":latest?"Последняя":b.Contains("beta")?"Бета":"";
                    var date=kind=="forge"?dates?.GetValueOrDefault(number):null;
                    var title=Text(b,17,ink,true);title.Width=222;
                    var info=Text(string.Join("   ",new[]{role,date}.Where(x=>!string.IsNullOrEmpty(x))),14,recommended?Good:muted);info.Width=310;
                    var row=Line(title,info,Text(b==selected?"Выбрана":"Выбрать",15,b==selected?Good:ink));
                    var button=ButtonFor(row,()=>{Dismiss();choose(b);},"Выпуск "+b,surface);
                    button.HorizontalContentAlignment=HorizontalAlignment.Left;
                    button.Padding=new Thickness(14,11,14,11);
                    list.Children.Add(Gap(button,0,0,0,6));
                }
                offset+=40;
                if(offset<matches.Length)list.Children.Add(ActionButton("Показать ещё",Append));
            }
            Append();
            if(matches.Length==0)list.Children.Add(Explain("По этому номеру ничего не найдено."));
        }
        Draw();query.TextChanged+=(_,_)=>Draw();query.Focus();
        if(kind!="forge"||dates!=null)return;
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
            string html=await http.GetStringAsync("https://files.minecraftforge.net/net/minecraftforge/forge/index_"+Uri.EscapeDataString(mc)+".html",timeout.Token);
            dates=new();
            foreach(Match m in Regex.Matches(html,"class=\"download-version\">\\s*([0-9.]+).{0,500}?class=\"download-time\" title=\"(\\d{4}-\\d\\d-\\d\\d)",RegexOptions.Singleline,TimeSpan.FromSeconds(1)))
                dates[m.Groups[1].Value]=string.Join(".",m.Groups[2].Value.Split('-').Reverse());
            forgeDates[mc]=dates;
            if(owner==popup && list.Children.Count<=41 && (list.Parent as ScrollViewer)?.VerticalOffset==0)Draw();
        }
        catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or RegexMatchTimeoutException or System.IO.IOException){}
    }
}
