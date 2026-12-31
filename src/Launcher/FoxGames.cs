using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    string FinishFoxGame(string title,int icon)
    {
        var fox=cfg.Fox;
        fox.CaughtFirefly??=fox.PlayTime>0;
        if(icon==27)fox.CaughtFirefly=true;
        fox.GamesWon++;
        fox.Learn(2);
        int start=fox.Trust;
        if(fox.PlayTime==0||FoxNow-fox.PlayTime is <0 or >=120)
        {
            fox.PlayTime=FoxNow;
            fox.AddTrust(4);
        }
        fox.Remember(title,icon);
        Save();
        FoxSound("pet");
        return fox.Trust>start?"   /   Доверие +"+(fox.Trust-start):"   /   В альбоме";
    }

    void FoxGames()
    {
        var f=cfg.Fox;
        if(f.JourneyEnd>0){FoxJourneys();return;}
        var body=Dialog("Мини-игры   /   "+f.Name,822);
        var board=new UniformGrid{Columns=2};
        void Game(string name,string hint,Image art,Action launch)
        {
            var info=new StackPanel{Width=232,VerticalAlignment=VerticalAlignment.Center};
            info.Children.Add(Text(name,20,ink));
            info.Children.Add(Gap(Explain(hint),0,8));
            var button=ButtonFor(Line(art,Gap(info,16)),launch,name,surface);
            button.Height=124;
            board.Children.Add(Gap(button,4,4,4,4));
        }
        Game("Рыбалка","Следи за поплавком и вытяни рыбку.",PondSprite(2,80),FoxFishing);
        Game("Раскопки","Найди шесть пар древних вещей.",DigFind(21,80),()=>FoxDig(false));
        Game("Поиск клада","Ищи сундук по подсказкам лисы.",DigFind(12,80),()=>FoxDig(true));
        Game("Светлячки","Поймай три огонька на поляне.",DigFind(27,80),FoxPlay);
        body.Children.Add(board);
        body.Children.Add(Gap(Explain("Побед   "+f.GamesWon+"   /   До 4 очков доверия за победу раз в две минуты."),0,14));
        body.Children.Add(Gap(Line(ActionButton("В домик",FoxHouse),Gap(ActionButton("Альбом",FoxAlbum),10)),0,16));
    }

    void FoxFishing()
    {
        var f=cfg.Fox;
        var body=Dialog("Рыбалка",754);
        var field=new Canvas{Width=696,Height=252,ClipToBounds=true};
        field.Children.Add(FoxPond());
        var fox=FoxScene(FoxPose(f));
        fox.RenderTransformOrigin=new Point(.5,.5);fox.RenderTransform=new ScaleTransform(-1,1);
        Canvas.SetLeft(fox,36);Canvas.SetTop(fox,52);field.Children.Add(fox);
        var marker=PondSprite(0,60);
        Canvas.SetLeft(marker,360);Canvas.SetTop(marker,ScenePosition(138));field.Children.Add(marker);
        body.Children.Add(field);
        var hint=Explain("Дождись поклёвки и нажми «Тянуть», пока поплавок под водой.",ink);
        body.Children.Add(Gap(hint,0,14));
        int state=0;
        var timer=new DispatcherTimer();
        void Cast()
        {
            state=0;
            marker.Source=PondSprite(0,60).Source;
            timer.Interval=TimeSpan.FromMilliseconds(Random.Shared.Next(1700,3601));
            timer.Start();
        }
        timer.Tick+=(_,_)=>{
            timer.Stop();
            if(state==0)
            {
                state=1;
                hint.Text="Клюёт! Тяни!";
                marker.Source=PondSprite(1,60).Source;
                timer.Interval=TimeSpan.FromMilliseconds(f.ReducedMotion?5000:2600);
                timer.Start();
            }
            else {hint.Text="Уплыла. Жди следующую поклёвку.";Cast();}
        };
        var actions=Line();
        var pull=ActionButton("Тянуть",()=>{
            timer.Stop();
            if(state==0){hint.Text="Пока рано. Дождись надписи «Клюёт!»";Cast();return;}
            if(state!=1)return;
            state=2;
            marker.Source=PondSprite(2,60).Source;
            Canvas.SetTop(marker,ScenePosition(102));
            hint.Text="Поймали золотую рыбку!"+FinishFoxGame("Рыбалка   /   Золотая рыбка",52);
            actions.Children.Clear();
            actions.Children.Add(ActionButton("Ещё раз",FoxFishing,true));
            actions.Children.Add(Gap(ActionButton("Мини-игры",FoxGames),10));
        },true);
        actions.Children.Add(pull);actions.Children.Add(Gap(ActionButton("Мини-игры",FoxGames),10));
        body.Children.Add(Gap(actions,0,14));
        body.Unloaded+=(_,_)=>timer.Stop();
        Cast();
    }

    void FoxDig(bool treasure)
    {
        int columns=treasure?6:4, rows=treasure?4:3;
        var body=Dialog(treasure?"Поиск клада":"Раскопки",842);
        var grid=new UniformGrid{Columns=columns,Rows=rows,Width=432,Height=treasure?288:312};
        var info=new StackPanel{Width=314};
        var f=cfg.Fox;
        info.Children.Add(FoxScene(FoxPose(f)));
        var score=Text("",20,brandColor);
        var hint=Explain(treasure?"Копай на поляне. Лиса подскажет, куда идти до сундука.":"Открой два участка. Если находки совпадут, они останутся видны.",ink);
        info.Children.Add(score);info.Children.Add(Gap(hint,0,14));
        body.Children.Add(Line(grid,Gap(info,24)));
        var footer=Line(ActionButton("Мини-игры",FoxGames));
        body.Children.Add(Gap(footer,0,14));
        int[] deck=[20,21,22,23,24,25,20,21,22,23,24,25];
        Random.Shared.Shuffle(deck);
        int target=Random.Shared.Next(columns*rows),moves=0,pairs=0,first=-1,second=-1;
        var cells=new Button[columns*rows];
        var solved=new bool[cells.Length];
        void Score()=>score.Text=treasure?"Раскопано   "+moves+" / 24":"Пары   "+pairs+" / 6";
        void Win(string title,int icon)
        {
            foreach(var cell in cells)cell.IsHitTestVisible=cell.Focusable=false;
            hint.Text=title+"!\n"+FinishFoxGame(title,icon).Trim(' ','/');
            footer.Children.Add(Gap(ActionButton("Ещё раз",()=>FoxDig(treasure),true),10));
        }
        Border Revealed(FrameworkElement content)
        {
            content.HorizontalAlignment=HorizontalAlignment.Center;
            content.VerticalAlignment=VerticalAlignment.Center;
            int side=treasure?60:80;
            return new Border{Child=content,Width=side,Height=side,Background=surface,BorderBrush=edge,BorderThickness=new Thickness(2)};
        }
        void Dig(int index)
        {
            if(solved[index]||pairs==6||treasure&&solved[target])return;
            if(treasure)
            {
                solved[index]=true;moves++;Score();
                int dx=target%columns-index%columns,dy=target/columns-index/columns;
                if(index==target){cells[index].Content=Revealed(DigFind(12,52));Win("Сундук найден",12);return;}
                int steps=Math.Abs(dx)+Math.Abs(dy);
                cells[index].Content=Revealed(Text(steps.ToString(),22,ink));
                hint.Text=(steps==1?"Совсем рядом! ":"")+(Math.Abs(dx)>Math.Abs(dy)?
                    (dx<0?"Иди влево.":"Иди вправо."):(dy<0?"Иди вверх.":"Иди вниз."))+
                    "\nЧисло на клетке показывает расстояние по прямым ходам.";
                return;
            }
            if(second>=0)
            {
                cells[first].Content=DigTile(false,first);
                cells[second].Content=DigTile(false,second);
                first=second=-1;
            }
            if(first==index)return;
            cells[index].Content=Revealed(DigFind(deck[index],64));
            if(first<0){first=index;hint.Text="Найди пару   /   "+FoxFindName(deck[index]);return;}
            if(deck[first]!=deck[index])
            {
                second=index;
                hint.Text="Разные находки. Запомни их и открой следующую клетку.";
                return;
            }
            solved[first]=solved[index]=true;
            first=-1;pairs++;Score();
            hint.Text="Пара найдена!";
            if(pairs==6)Win("Все пары найдены",21);
        }
        for(int i=0;i<cells.Length;i++)
        {
            int index=i;
            var cell=ButtonFor(DigTile(treasure,index),()=>Dig(index),"Участок "+(i+1),surface);
            cell.Style=(Style)FindResource("Pet");
            cell.MouseEnter+=(_,_)=>{if(!solved[index])cell.Opacity=.8;};
            cell.MouseLeave+=(_,_)=>cell.Opacity=1;
            cell.Click+=(_,_)=>cell.Opacity=1;
            if(inspect)cell.Tag=treasure?(i==target?1:0):deck[i];
            cells[i]=cell;grid.Children.Add(Gap(cell,2,2,2,2));
        }
        Score();
    }
}
