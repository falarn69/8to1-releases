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
        Game("Раскопки","Найди шесть пар древних вещей.",FoxFindArt(21,80),()=>FoxDig(false));
        Game("Поиск клада","Ищи сундук по подсказкам лисы.",ItemArt(12,80),()=>FoxDig(true));
        Game("Светлячки","Поймай три огонька на поляне.",FoxFindArt(27,80),FoxPlay);
        body.Children.Add(board);
        body.Children.Add(Gap(Explain("Побед   "+f.GamesWon+"   /   До 4 очков доверия за победу раз в две минуты."),0,14));
        body.Children.Add(Gap(Line(ActionButton("В домик",FoxHouse),Gap(ActionButton("Альбом",FoxAlbum),10)),0,16));
    }

    static Image PondSprite(int state,int size)
    {
        var p=new Pixels(20,20);
        void R(int x,int y,int w,int h,uint color)=>p.Rect(x,y,w,h,color);
        const uint ink=0x1B243F;
        if(state==2)
        {
            R(1,6,3,9,ink);R(4,8,2,5,ink);R(6,6,11,9,ink);R(8,5,6,11,ink);R(16,8,3,5,ink);
            R(2,7,1,7,0xF78251);R(3,9,4,3,0xDF573E);R(9,4,4,2,0xD54E49);
            R(7,7,9,7,0xDE5544);R(9,6,5,9,0xFF9A48);R(14,9,4,3,0xFFB660);
            R(8,12,8,2,0xFFE7AE);R(9,7,2,6,0xFFF9E6);R(14,8,2,3,ink);R(14,8,1,1,0xFFFFFF);
            R(6,1,1,2,0x9FE5FB);R(17,4,2,2,0xA1F2F9);R(4,16,2,2,0xA1F2F9);
        }
        else
        {
            int y=state==0?4:8;
            R(8,y,4,9,ink);R(6,y+3,8,6,ink);R(9,y+1,2,3,0xFFEDD3);
            R(7,y+4,6,3,0xF14943);R(7,y+7,6,2,0xFFF2C1);
            R(3,13,14,1,0x90E7F7);R(6,15,7,1,0x579CB5);
            if(state==1){R(4,6,1,3,0xDAFDFF);R(15,8,2,2,0xDAFDFF);R(9,0,2,4,0xFFEA82);R(9,5,2,1,0xFFEA82);}
        }
        return Sharp(p.Image(),size);
    }

    static Image FoxPond()
    {
        var p=new Pixels(232,84);
        var rng=new Random(76);
        for(int y=0;y<84;y++)
            p.Rect(0,y,232,1,y<38?Pixels.Mix(0x595298,0xFFBB86,y/38d):Pixels.Mix(0x487B9E,0x122F52,(y-38)/46d));
        p.Glow(168,29,30,0xFFCB7A,.82);
        for(int y=-9;y<=9;y++)
        {
            int span=(int)Math.Sqrt(82-y*y);
            p.Rect(168-span,29+y,span*2,1,0xFFF3AD);
        }
        for(int x=0;x<232;x+=3)
        {
            int h=6+(int)(6*Math.Cos(x/18d));
            p.Rect(x,38-h,3,h,0x545484);
            if(x<85||x>195)p.Rect(x,33-rng.Next(6),3,11,0x323C65);
        }
        for(int i=0;i<100;i++)
        {
            int x=rng.Next(232),y=rng.Next(41,84);
            p.Rect(x,y,rng.Next(2,13),1,Math.Abs(x-164)<13&&y<67?0xF5C785u:0x5287A1u);
        }
        for(int i=0;i<6;i++)
        {
            p.Rect(0,59+i*4,84-i*5,4,i==0?0x8BBD65u:i==1?0x3D845Eu:0x252641u);
            p.Rect(4+i*8,53-i%3,2,6+i%3,0x57925E);
        }
        for(int x=68;x<=130;x++)
        {
            int y=57-(x-68)/2;
            p.Rect(x,y,1,3,0x341E3A);p.Rect(x,y,1,1,0xFFC373);
        }
        p.Rect(130,26,1,32,0xE2DFE9);
        var image=Sharp(p.Image(),696);image.Height=252;return image;
    }

    void FoxFishing()
    {
        var f=cfg.Fox;
        var body=Dialog("Рыбалка",754);
        var field=new Canvas{Width=696,Height=252,ClipToBounds=true};
        field.Children.Add(FoxPond());
        var fox=Sharp(Camp.Fox(true,f.Coat,f.Hat,extraWear:f.ExtraWear),160);
        fox.RenderTransformOrigin=new Point(.5,.5);fox.RenderTransform=new ScaleTransform(-1,1);
        Canvas.SetLeft(fox,48);Canvas.SetTop(fox,56);field.Children.Add(fox);
        var marker=PondSprite(0,60);
        Canvas.SetLeft(marker,362);Canvas.SetTop(marker,138);field.Children.Add(marker);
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
            Canvas.SetTop(marker,102);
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

    static Image DigTile(bool grass,int seed)
    {
        var p=new Pixels(16,16);
        var rng=new Random(seed+81);
        p.Rect(0,0,16,16,grass?0x315A47u:0x854733u);
        p.Rect(1,1,14,13,grass?0x568B51u:0xC8814Fu);
        p.Rect(1,1,14,1,grass?0x94C968u:0xF8BA72u);
        for(int i=0;i<10;i++)
            p.Rect(rng.Next(1,13),rng.Next(3,13),rng.Next(1,4),1,
                grass?(i%2==0?0x6EAB5Bu:0x407549u):(i%2==0?0xAE633Cu:0xE69F62u));
        if(grass)
        {
            p.Rect(6,6,1,4,0xAACF6E);p.Rect(7,8,2,2,0x85BE62);p.Rect(9,7,1,2,0xC3D886);
        }
        else
        {
            p.Rect(5,6,6,4,0x975236);p.Rect(6,5,4,4,0xE9BF92);p.Rect(6,6,2,3,0xA86F53);
        }
        return Sharp(p.Image(),grass?60:80);
    }

    void FoxDig(bool treasure)
    {
        int columns=treasure?6:4, rows=treasure?4:3;
        var body=Dialog(treasure?"Поиск клада":"Раскопки",842);
        var grid=new UniformGrid{Columns=columns,Rows=rows,Width=432,Height=treasure?288:312};
        var info=new StackPanel{Width=314};
        var f=cfg.Fox;
        info.Children.Add(Sharp(Camp.Fox(true,f.Coat,f.Hat,extraWear:f.ExtraWear),120));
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
                if(index==target){cells[index].Content=Revealed(ItemArt(12,48));Win("Сундук найден",12);return;}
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
            cells[index].Content=Revealed(FoxFindArt(deck[index],64));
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