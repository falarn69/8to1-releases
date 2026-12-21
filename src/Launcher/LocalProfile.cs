using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace LauncherLab;

public partial class MainWindow
{
    void LocalProfile(bool first = false, bool quick = false)
    {
        var d = Dialog(first ? "Добро пожаловать в 8to1" : quick ? "Игровые ники" : "Локальный профиль", 824);
        firstMode = first;
        if(first)
        {
            var welcome=new StackPanel();
            welcome.Children.Add(Type("Настрой свой профиль",20));
            welcome.Children.Add(Gap(Explain("Выбери ник и тему. Позже их можно изменить."),0,8));
            var banner=Box(Line(Logo(58),Gap(welcome,18)),14);
            banner.Background=surface;
            d.Children.Add(banner);
        }
        else d.Children.Add(Explain("Ники сохраняются на компьютере. Аккаунт друзей остаётся прежним."));
        var name = Field(cfg.Nickname, "Никнейм");
        name.MaxLength = 16;
        name.Tag="Например, Fox_81";
        d.Children.Add(Gap(Text("Никнейм   /   до 16 символов", 16, muted), 0, 17, 0, 6));
        d.Children.Add(name);
        var error = Text("", 16, Light?C("A02A35"):C("FF9786"));
        d.Children.Add(Gap(error, 0, 4));
        int theme = cfg.Theme;
        bool lite = cfg.Lite;
        if (!quick)
        {
            var colors = Line();
            var effects = Line();
            void Draw()
            {
                colors.Children.Clear();
                effects.Children.Clear();
                for (int n = 0; n < themes.Length; n++)
                {
                    int i = n;
                    var b = ActionButton(themes[i].Split(' ')[0], () => { theme = i; Draw(); }, i == theme);
                    var t=themes[i].Split();
                    var chips=Line();
                    foreach(var j in new[]{1,5,6})chips.Children.Add(new Border{Background=C(t[j]),Width=11,Height=20});
                    b.Content=Line(chips,Gap(Text(t[0],14,i==theme?onAccent:ink),8));
                    b.Padding=new Thickness(first?10:5,6,first?10:5,6);
                    colors.Children.Add(Gap(b, 0, 0, 7));
                }
                effects.Children.Add(ActionButton("С анимациями", () => { lite = false; Draw(); }, !lite));
                effects.Children.Add(Gap(ActionButton("Экономный режим", () => { lite = true; Draw(); }, lite), 8));
            }
            Draw();
            d.Children.Add(Gap(Text("Тема", 16, muted), 0, 6, 0, 8));
            d.Children.Add(colors);
            d.Children.Add(Gap(Text("Интерфейс", 16, muted), 0, 17, 0, 8));
            d.Children.Add(effects);
        }
        void Apply()
        {
            var nick = name.Text.Trim();
            if (nick.Length == 0 || nick.Any(char.IsControl) || nick.Any(c => char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
            {
                error.Text = "Введи ник, чтобы продолжить.";
                name.Focus();
                return;
            }
            var old = (cfg.Nickname, cfg.Theme, cfg.Lite);
            (cfg.Nickname, cfg.Theme, cfg.Lite) = (nick, theme, lite);
            var saved=cfg.SavedNicks;
            cfg.SavedNicks=new[]{nick,old.Nickname}.Concat(saved).Where(n=>!string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (!TrySave()) { cfg.SavedNicks=saved;(cfg.Nickname, cfg.Theme, cfg.Lite) = old; return; }
            Go(first ? 0 : current);
            if(first)Notify("Профиль готов","Открой «Мои сборки», чтобы выбрать игру и добавить моды.");

        }
        if(quick){
            d.Children.Add(Gap(Text("Сохранённые ники",16,muted),0,8,0,6));
            var list=List(d,186);
            void Fill(){
                list.Children.Clear();
                foreach(var n in new[]{cfg.Nickname}.Concat(cfg.SavedNicks).Where(n=>!string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase)){
                    bool active=n==cfg.Nickname;
                    var label=Text(n);label.Width=390;
                    var row=Line(label);
                    if(active)row.Children.Add(Text("Выбран",16,accent));
                    else{
                        row.Children.Add(ActionButton("Выбрать",()=>{name.Text=n;Apply();}));
                        row.Children.Add(Gap(ActionButton("Убрать",()=>{
                            var old=cfg.SavedNicks;
                            cfg.SavedNicks=old.Where(x=>!StringComparer.OrdinalIgnoreCase.Equals(n,x)).ToList();
                            if(!TrySave())cfg.SavedNicks=old;
                            Fill();
                        }),8));
                    }
                    row.Height=52;list.Children.Add(row);
                }
            }
            Fill();
        }
        var actions = Line(ActionButton(first ? "Продолжить" : "Сохранить", Apply, true));
        if(first)actions.Children.Add(Gap(Text("Дальше можно создать сборку или выбрать версию игры.",14,muted),16));
        if (!first) actions.Children.Add(Gap(ActionButton("Отмена", Dismiss), 10));
        d.Children.Add(Gap(actions, 0, 20));
        name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Apply(); } };
        name.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
    }

    Button NickButton()
    {
        var nick = Type(cfg.Nickname, 16, System.Windows.Media.Brushes.White);
        nick.Width = 232;
        var b = ButtonFor(Line(SkinFace(), Gap(nick, 10), Text("Сменить", 16, C("C2CFDF"))),
            () => LocalProfile(quick: true), "Изменить ник", C("CC23334A"));
        b.Height = 42;
        b.Padding = new Thickness(8, 0, 8, 0);
        b.ToolTip = "Локальный профиль 8to1";
        return b;
    }
}
