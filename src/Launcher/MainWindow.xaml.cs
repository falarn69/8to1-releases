using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;
namespace LauncherLab;

public partial class MainWindow
{
    StackPanel Screen(string title, UIElement? right = null)
    {
        var s = new StackPanel { Margin = new Thickness(50, 84, 50, 18) };
        Page.Children.Add(s);
        var header = new DockPanel { Height = 57, Margin = new Thickness(0, 0, 0, 15) };
        s.Children.Add(header);
        if (right != null)
        {
            DockPanel.SetDock(right, Dock.Right);
            header.Children.Add(right);
        }
        header.Children.Add(cfg.Carved?Line(new Border{Background=accent,Width=6,Height=32},Gap(Type(title,32),14)):Type(title,32));
        return s;
    }
    Border Box(UIElement content, double pad = 22) => new() { Child = content, Background = panel, BorderThickness=new Thickness(cfg.Carved?2:0),BorderBrush=surface, Padding = new Thickness(Math.Max(0,pad-(cfg.Carved?2:0))), CornerRadius = new CornerRadius(0) };
    TextBox Field(string text, string title)
    {
        var f = new TextBox { FontFamily = display, Text = text, Height = 44, FontSize = 16, Foreground = ink, CaretBrush = ink, BorderBrush = Light ? C("869FB9") : muted, Background = Light ? Brushes.White : surface, ToolTip = title };
        AutomationProperties.SetName(f, title);
        return f;
    }
    void Settings()
    {
        var controls = Line(Gap(ActionButton("Профиль", () => LocalProfile()),0,0,10),ActionButton("Пейзаж", WorldOptions));
        controls.Children.Add(Gap(ActionButton("Обновления",()=>About8to1(true)),8));
        controls.Children.Add(Gap(ActionButton("Обратная связь", Feedback),8));
        controls.Children.Add(Gap(ActionButton("О 8to1",()=>About8to1()),8));
        var s = Screen("Настройки", controls);
        var styles = new StackPanel();
        s.Children.Add(Box(styles));
        var appearance=new DockPanel();
        var choices=Line();
        DockPanel.SetDock(choices,Dock.Right);
        choices.Children.Add(Gap(Text("Стиль интерфейса",16,muted),0,0,16));
        foreach(bool carved in new[]{false,true}){
            string caption=carved?"Резные панели":"Классика";
            var choice=ActionButton(caption,()=>{
                if(cfg.Carved==carved)return;
                cfg.Carved=carved;Save();Go(4);
            },cfg.Carved==carved);
            choice.ToolTip=carved?"Рамки, дерево и пиксельные детали":"Простые кнопки без текстуры";
            choices.Children.Add(Gap(choice,8));
        }
        appearance.Children.Add(choices);
        appearance.Children.Add(Type("Оформление",24));
        styles.Children.Add(appearance);
        var colors = new UniformGrid { Columns = 5, Margin = new Thickness(-5, 12, -5, 0) };
        styles.Children.Add(colors);
        foreach (int i in new[] { 0, 4, 2, 1, 3 })
        {
            var t = themes[i].Split();
            var palette = Line();
            foreach (int j in new[] { 1, 2, 6 })
                palette.Children.Add(new Border { Background = C(t[j]), Width = 9, Height = 22 });
            var label = Line(palette, Gap(Text(t[0],14,C(t[3]),true),10));
            if (cfg.Theme == i)
                label.Children.Add(Gap(Mark("check", C(t[3]), 1), 8));
            var b = ButtonFor(label, () => { cfg.Theme = i; Save(); Go(4); }, t[0], C(t[5]));
            b.Height = 53;
            b.BorderThickness = new Thickness(2);
            b.BorderBrush = cfg.Theme == i ? accent : Brushes.Transparent;
            colors.Children.Add(Gap(b, 5, 0, 5));
        }
        var both = new Grid { Margin = new Thickness(0, 16, 0, 0), Height = 293 };
        s.Children.Add(both);
        both.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(544) });
        both.ColumnDefinitions.Add(new ColumnDefinition());
        var left = new StackPanel();
        var right = new StackPanel();
        both.Children.Add(Gap(Box(left, 25), 0, 0, 8));
        var side = Gap(Box(right, 25), 8);
        Grid.SetColumn(side, 1);
        both.Children.Add(side);
        var soundHeader=new DockPanel();
        var own=ActionButton("Свои звуки",MySounds,cfg.MyClick||cfg.MyConfirm);
        DockPanel.SetDock(own,Dock.Right);soundHeader.Children.Add(own);
        soundHeader.Children.Add(Type("Звуки",24));left.Children.Add(soundHeader);
        left.Children.Add(Gap(Text(cfg.MyClick||cfg.MyConfirm?"Свой звук • Набор заменит его.":"Нажми на набор, чтобы послушать.", 14, muted), 0, 4, 0, 10));
        var sounds = new UniformGrid { Columns = 5, Margin = new Thickness(-4, 0, -4, 0) };
        left.Children.Add(sounds);
        for (int j = 0; j < soundNames.Length; j++)
        {
            int i = j;
            bool active = cfg.Tone == i && (i==0||!(cfg.MyClick||cfg.MyConfirm));
            var waveform = Line();
            int[][] levels = [[3, 3, 3, 3, 3, 3, 3], [8, 23, 15, 7, 5, 4, 3], [5, 11, 18, 24, 18, 11, 5], [8, 21, 8, 21, 8, 21, 8], [5, 12, 8, 24, 13, 16, 5]];
            foreach (int h in levels[i])
                waveform.Children.Add(Gap(new Border { Width = 4, Height = h, CornerRadius = new CornerRadius(0), Background = active ? C("20192C") : ink }, 2));
            waveform.Height = 25;
            waveform.HorizontalAlignment = HorizontalAlignment.Center;
            var part = new StackPanel();
            part.Children.Add(waveform);
            part.Children.Add(Gap(Text(soundNames[i], 14, active ? C("20192C") : ink, true), 0, 6));
            var b = ButtonFor(part, () => { cfg.Tone = i; if (i > 0){cfg.LastTone=i;cfg.MyClick=cfg.MyConfirm=false;} Save(); Sound(true); Go(4); }, soundNames[i], active ? accent : surface, false);
            b.Height = 76;
            sounds.Children.Add(Gap(b, 4, 0, 4));
        }
        var vol = new DockPanel { Margin = new Thickness(0, 17, 0, 4) };
        var percent = Text($"{cfg.Volume:P0}", 15, ink, true);
        DockPanel.SetDock(percent, Dock.Right);
        vol.Children.Add(percent);
        vol.Children.Add(Text("Громкость", 15, ink, true));
        left.Children.Add(vol);
        var slider = new Slider { Minimum = 0, Maximum = 100, Value = cfg.Volume * 100, SmallChange = 1, LargeChange = 10, IsSnapToTickEnabled = true, TickFrequency = 1, Background = surface, Foreground = accent };
        AutomationProperties.SetName(slider, "Громкость");
        slider.ValueChanged += (_, e) => { cfg.Volume = e.NewValue / 100; percent.Text = $"{cfg.Volume:P0}"; if (cfg.Volume == 0) Quiet(); };
        void Volume()
        {
            Save();
            Chrome();
            Sound(true);
        }
        slider.PreviewMouseLeftButtonUp += (_, _) => { if (slider.IsMouseOver) Volume(); };
        slider.LostMouseCapture += (_, _) => { if (!slider.IsMouseOver) Volume(); };
        slider.KeyUp += (_, _) => Volume();
        left.Children.Add(slider);
        right.Children.Add(Type("Лаунчер", 25));
        var eco = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var toggle = ActionButton(cfg.Lite ? "Включён" : "Выключен", () => { cfg.Lite = !cfg.Lite; Save(); Go(4); }, cfg.Lite);
        DockPanel.SetDock(toggle, Dock.Right);
        eco.Children.Add(toggle);
        eco.Children.Add(Text("Экономный режим", 16, ink, true));
        right.Children.Add(eco);
        right.Children.Add(Gap(Text("Без анимаций и заставки.", 14, muted), 0, 5, 0, 19));
        right.Children.Add(Text("Папка новых сборок", 15, ink, true));
        var path = Gap(Text(cfg.Folder, 14, muted), 0, 4, 0, 10);
        path.ToolTip = cfg.Folder;
        right.Children.Add(path);
        var pick = ActionButton("Выбрать папку", () =>
        {
            var d = new OpenFolderDialog { Title = "Папка для новых сборок" };
            if (d.ShowDialog(this) == true)
            {
                if (Official(d.FolderName))
                {
                    Notice("Выбери другую папку", "8to1 хранит файлы отдельно от .minecraft.");
                    return;
                }
                cfg.Folder = System.IO.Path.Combine(d.FolderName, "8to1-Library");
                Save();
                Go(4);
            }
        });
        pick.Content = Line(Mark("folder", ink), Gap(Type("Выбрать папку", 16), 10));
        pick.HorizontalAlignment = HorizontalAlignment.Left;
        right.Children.Add(pick);
    }
}


