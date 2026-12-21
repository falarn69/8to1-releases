using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LauncherLab;

public partial class MainWindow
{
    // Store screen state, never live WPF controls or callbacks to old pages.
    sealed class Route(int page, string id="", string kind="", Pack? draft=null, bool separate=false)
    {
        public readonly int PageId=page;
        public readonly string Id=id;
        public string Kind=kind;
        public Pack? Draft=draft;
        public readonly bool Separate=separate;
        public string Query="", Channel="release", Platform="vanilla", SelectedProject="";
        public int Offset;
        public double Scroll;
        public bool MatchVersion;
        public Dictionary<int,System.Text.Json.JsonElement[]> Cached=new();
        public int Total;
    }
    readonly List<Route> past=[],future=[];
    Route route=new(-1);
    void RecordRoute(Route next)
    {
        if(ReferenceEquals(route,next))return;
        if(route.PageId!=-1)
        {
            past.Add(route);
            if(past.Count>50)past.RemoveAt(0);
        }
        future.Clear();
        route=next;
    }
    void Step(bool forward)
    {
        if(popup!=null||operation!=null)return;
        var source=forward?future:past;
        var destination=forward?past:future;
        while(source.Count>0)
        {
            var next=source[^1];
            source.RemoveAt(source.Count-1);
            if(next.Id!=""&&!cfg.Packs.Any(p=>p.Id==next.Id))continue;
            destination.Add(route);
            route=next;
            switch(route.PageId)
            {
                case 9: Manage(cfg.Packs.First(p=>p.Id==route.Id));break;
                case 10:
                    var index=route.Id==""?-1:cfg.Packs.FindIndex(p=>p.Id==route.Id);
                    Edit(route.Draft!,index,route.Separate,true);break;
                default: Go(route.PageId);break;
            }
            return;
        }
        Chrome();
    }
    void HistoryKeys(object sender,KeyEventArgs e)
    {
        if(popup!=null || Keyboard.Modifiers!=ModifierKeys.Alt)return;
        var key=e.Key==Key.System?e.SystemKey:e.Key;
        if(key is Key.Left or Key.Right){Step(key==Key.Right);e.Handled=true;}
    }
    void NavigationButtons()
    {
        var nav=Line();
        var fill=current==0?C("DF151C32"):surface;
        var color=current==0?System.Windows.Media.Brushes.White:ink;
        foreach(bool forward in new[]{false,true})
        {
            string label=forward?"Вперёд":"Назад";
            var icon=Mark("back",color);
            if(forward){icon.RenderTransformOrigin=new Point(.5,.5);icon.RenderTransform=new System.Windows.Media.ScaleTransform(-1,1);}
            var button=ButtonFor(icon,()=>Step(forward),label,fill);
            button.Width=46;button.Height=42;
            button.ToolTip=label+(forward?"  Alt + →":"  Alt + ←");
            button.IsEnabled=(forward?future:past).Any(r=>r.Id==""||cfg.Packs.Any(p=>p.Id==r.Id));
            nav.Children.Add(Gap(button,0,0,7));
        }
        if(current!=0)
        {
            var home=ButtonFor(Line(Mark("home",color),Gap(Text("Главная",15,color),9)),()=>Go(0),"На главную",fill);
            home.Height=42;home.Padding=new Thickness(12,0,12,0);
            nav.Children.Add(home);
        }
        nav.HorizontalAlignment=HorizontalAlignment.Left;
        nav.VerticalAlignment=VerticalAlignment.Center;
        Bar.Children.Add(Gap(nav,current==0?(cfg.Compact?104:258):211));
    }
    void StartPack(string name="",string platform="fabric")
    {
        RecordRoute(new Route(11){Query=name,Platform=platform});
        Go(11);
    }
    void PackIntro()
    {
        var s=Screen("Создать сборку",ActionButton("Мои сборки",()=>Go(3)));
        var body=new StackPanel();
        body.Children.Add(Line(Badge("1   Название",true),Gap(Badge("2   Версия игры",false),10),Gap(Badge("3   Загрузчик",false),10)));
        body.Children.Add(Gap(Type("Как назовём сборку?",24),0,25,0,12));
        var input=Field(route.Query,"Название сборки");
        input.MaxLength=50;input.Tag="Например, Выживание с друзьями";
        body.Children.Add(input);
        body.Children.Add(Gap(Explain("У каждой сборки отдельная папка с мирами, настройками и модами. Версию Minecraft и загрузчик выберешь дальше.",muted),0,15));
        var error=Gap(Text("",15,ink),0,16,0,16);body.Children.Add(error);
        void Next()
        {
            var name=input.Text.Trim();
            if(name.Length==0){error.Text="Введи название сборки.";return;}
            if(cfg.Packs.Any(x=>!x.Standalone && x.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))
            {error.Text="У тебя уже есть сборка с таким названием.";return;}
            var next=new Route(12,kind:name){Platform=route.Platform};
            RecordRoute(next);Go(12);
        }
        input.TextChanged+=(_,_)=>{route.Query=input.Text;error.Text="";};
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Next();};
        body.Children.Add(Line(ActionButton("Далее  /  Версия игры",Next,true),Gap(ActionButton("Отмена",()=>Go(3)),10)));
        s.Children.Add(Box(body,26));input.Focus();
    }
    void FinishEditor()
    {
        past.RemoveAll(x=>x.PageId is 11 or 12 or 10);
        future.Clear();
        route=new Route(-1);
    }
}
