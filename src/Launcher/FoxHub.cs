using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LauncherLab;

public sealed partial class FoxSave
{
    public bool ReducedMotion { get; set; }
    public bool FoxAudio { get; set; } = true;
    public int ExtraWear { get; set; }
}

internal static partial class Camp
{
    static void DrawFoxGear(Pixels p, int wear, int wag)
    {
        if(wear==0)return;
        const uint ink=0x291e31;
        if((wear & 192)!=0)
        {
            bool comet=(wear & 64)!=0;
            for(int i=0;i<12;i++)
            {
                int y=24+wag*i/10-Math.Max(i-5,0);
                p.Rect(24+i,y-1,1,7,ink);
                p.Rect(24+i,y,1,5,comet?0x765ad7u:0xef9758u);
                p.Rect(24+i,y,1,2,i>7?0xfff4e3u:comet?0x65e2ffu:0xffbc79u);
                if(i>7)p.Rect(24+i,y+2,1,3,comet?0xc2ecffu:0xffe6c6u);
            }
            if(comet){
                p.Rect(34,12+wag,1,5,0xffef99);
                p.Rect(33,14+wag,3,1,0xffef99);
                p.Rect(29,17+wag,1,1,0xffffff);
            }
        }
        if((wear & 16)!=0){
            for(int y=16;y<25;y++){
                p.Rect(18,y,9+(y-16)/2,1,ink);
                p.Rect(19,y,7+(y-16)/2,1,y==24?0xffcf64u:0xab324cu);
            }
            p.Rect(22,17,2,6,0xdf5365);
        }
        if((wear & 1)!=0){
            p.Rect(18,13,10,12,ink);
            p.Rect(19,14,8,10,0x854735);
            p.Rect(19,14,8,4,0xe29b50);
            p.Rect(19,14,8,1,0xffd18c);
            p.Rect(21,19,5,4,0xbf693c);
            p.Rect(22,17,2,3,0xffde79);
            p.Rect(20,12,5,1,ink);
        }
        if((wear & 2)!=0){
            for(int j=0;j<3;j++){
                int length=11-j*2;
                for(int i=0;i<length;i++){
                    int y=17+j*2-i/2;
                    p.Rect(20+i,y-1,1,4,ink);
                    p.Rect(20+i,y,1,2,j==0?0xf9fcffu:j==1?0xacebffu:0x75afeeu);
                }
            }
        }
    }
}

public partial class MainWindow
{
    void FoxHub(StackPanel shelf, FrameworkElement scene, bool returned)
    {
        var f=cfg.Fox;
        Button Tile(string label,int icon,Action click,bool primary=false)
        {
            var content=Line(ItemArt(icon,32),Gap(Text(label,16,primary?onAccent:ink),14));
            var btn=ButtonFor(content,click,label,primary?accent:surface);
            btn.HorizontalContentAlignment=HorizontalAlignment.Left;
            btn.Padding=new Thickness(16,0,6,0);
            btn.Width=259;
            btn.Height=56;
            return btn;
        }
        void Row(Button a,Button b)=>shelf.Children.Add(Gap(Line(a,Gap(b,10)),0,0,0,8));
        Row(Tile("Забота",0,FoxCare),Tile(returned?"Забрать находку":f.JourneyEnd>0?"В пути":"Экспедиции",11,FoxJourneys,true));
        Row(Tile("Мини-игры",12,FoxGames),Tile("Альбом",24,FoxAlbum));
        Row(Tile("Гардероб",4,FoxWardrobe),Tile("Комната",21,RoomEditor));
        Row(Tile("Книга находок",2,FoxBook),Tile("Достижения",6,FoxAchievements));
        Row(Tile("В гости",22,FoxFriends),Tile("Фото и звук",19,()=>FoxPreferences(scene)));
    }

    void FoxPreferences(FrameworkElement scene)
    {
        var f=cfg.Fox;
        var original=FoxPicture(scene);
        var body=Dialog("Фото и звук",970);
        var preview=new Grid{Width=448,Height=304};
        var still=Sharp(original,448);
        still.Height=304;
        preview.Children.Add(still);
        var options=new StackPanel{Width=428};
        body.Children.Add(Line(preview,Gap(options,28)));
        void Refresh()
        {
            options.Children.Clear();
            options.Children.Add(Text("Детализация",22,ink));
            options.Children.Add(Gap(Explain("Для домика, лисы и мини-игр"),0,6));
            var choices=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
            foreach(int size in new[]{16,32,64})
            {
                var choice=ActionButton(size+"x",()=>{
                    if(f.TextureSize==size)return;
                    f.TextureSize=size;
                    Save();
                    preview.Children.Clear();
                    preview.Children.Add(RoomView(f,false));
                    Refresh();
                },size==f.TextureSize);
                choices.Children.Add(Gap(choice,0,0,size==64?0:8));
            }
            options.Children.Add(Gap(choices,0,14));
            var description=f.TextureSize switch{
                16=>"Ваниль   /   Крупные пиксели",
                64=>"Детально   /   Фактура и блики",
                _=>"Классика   /   Обычные пиксели"
            };
            options.Children.Add(Gap(Text(description,16,brandColor),0,10));
            options.Children.Add(Gap(Line(
                ActionButton(f.ReducedMotion?"Анимации выкл":"Анимации вкл",()=>{
                    f.ReducedMotion=!f.ReducedMotion;
                    Save();
                    preview.Children.Clear();
                    preview.Children.Add(RoomView(f,false));
                    Refresh();
                },!f.ReducedMotion),
                Gap(ActionButton(f.FoxAudio?"Звук вкл":"Звук выкл",()=>{
                    f.FoxAudio=!f.FoxAudio;Save();Refresh();FoxSound("pet");
                },f.FoxAudio),10)),0,22));
            options.Children.Add(Gap(Explain("Громкость меняется в настройках лаунчера. Экономный режим ограничивает анимации."),0,12));
        }
        Refresh();
        body.Children.Add(Gap(Line(ActionButton("Сохранить PNG",()=>SaveFoxPhoto(FoxPicture(preview)),true),
            Gap(ActionButton("Назад",FoxHouse),10)),0,16));
    }

    static BitmapSource FoxPicture(FrameworkElement view)
    {
        view.UpdateLayout();
        var bitmap=new RenderTargetBitmap(Math.Max(1,(int)Math.Round(view.ActualWidth)),Math.Max(1,(int)Math.Round(view.ActualHeight)),96,96,PixelFormats.Pbgra32);
        var canvas=new DrawingVisual();
        using(var render=canvas.RenderOpen())
            render.DrawRectangle(new VisualBrush(view),null,new Rect(view.RenderSize));
        bitmap.Render(canvas);bitmap.Freeze();
        return bitmap;
    }

    void SaveFoxPhoto(BitmapSource image)
    {
        var dlg=new Microsoft.Win32.SaveFileDialog{FileName="8to1-Fox-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png",Filter="PNG|*.png",DefaultExt=".png"};
        if(dlg.ShowDialog(this)!=true)return;
        try{
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var output=File.Create(dlg.FileName))encoder.Save(output);
            Notify("Фото сохранено",Path.GetFileName(dlg.FileName));
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
            MessageBox.Show(this,"Попробуй сохранить снимок в другой папке.","Фото лисы");
        }
    }

    void FoxWardrobe()
    {
        var f=cfg.Fox;
        var body=Dialog("Гардероб",980);
        var preview=new StackPanel{Width=242};
        var choices=new StackPanel{Width=652};
        body.Children.Add(Line(preview,Gap(choices,20)));
        void Draw()
        {
            preview.Children.Clear();choices.Children.Clear();
            preview.Children.Add(Box(FoxScene(FoxPose(f)),18));
            preview.Children.Add(Gap(Explain("Шапки, шарф и очки выбираются во вкладке «Облик». На спину можно надеть одну вещь."),0,10));
            preview.Children.Add(Gap(ActionButton("Снять всё",()=>{f.ExtraWear=0;f.Hat=0;Save();Draw();}),0,10));
            choices.Children.Add(Text("Окрас",16,muted));
            var colors=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
            choices.Children.Add(Gap(colors,0,6));
            for(int i=0;i<8;i++){
                int index=i;
                bool owned=i<4||f.HasFind(i+36);
                string title=i<4?coats[i]:FoxFindName(i+36);
                var card=new StackPanel();
                var portrait=FoxPose(new FoxSave{Coat=i});
                var crop=VanillaArt ? new Int32Rect(0,6,40,28) : new Int32Rect(0,12,80,56);
                var art=Sharp(new CroppedBitmap(portrait,crop),80);
                art.Height=56;
                card.Children.Add(art);
                var label=Text(title,16,f.Coat==i?onAccent:ink);
                label.HorizontalAlignment=HorizontalAlignment.Center;card.Children.Add(label);
                var button=ButtonFor(card,()=>{f.Coat=index;Save();Draw();},title,f.Coat==i?accent:surface);
                button.Height=88;button.IsEnabled=owned;
                colors.Children.Add(Gap(button,0,0,6,6));
            }
            choices.Children.Add(Gap(Text("Аксессуары   /   Серые вещи можно найти в пути",16,muted),0,6,0,6));
            var items=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
            choices.Children.Add(items);
            for(int i=0;i<8;i++){
                int id=32+i,bit=1<<i;
                int group=i is 0 or 1 or 4?19:i is 6 or 7?192:bit;
                bool on=(f.ExtraWear&bit)!=0;
                var content=Line(FoxFindArt(id,32),Gap(Text(FoxFindName(id),16,on?onAccent:ink),6));
                var button=ButtonFor(content,()=>{
                    f.ExtraWear=(f.ExtraWear&~group)|(on?0:bit);
                    Save();Draw();
                },FoxFindName(id),on?accent:surface);
                button.Height=52;button.IsEnabled=f.HasFind(id);
                items.Children.Add(Gap(button,0,0,6,6));
            }
        }
        Draw();
        body.Children.Add(Gap(Line(ActionButton("Готово",FoxHouse,true),Gap(ActionButton("Книга находок",FoxBook),10)),0,12));
    }

    void FoxSound(string kind)
    {
        if(inspect||cfg.Tone==0||cfg.Volume<=0||!cfg.Fox.FoxAudio)return;
        const int rate=22050;
        int n=(int)(rate*(kind=="gift"?.46:.28));
        using var buffer=new MemoryStream();
        using var writer=new BinaryWriter(buffer);
        writer.Write("RIFF"u8);writer.Write(36+2*n);writer.Write("WAVEfmt "u8);
        writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);
        writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write("data"u8);writer.Write(2*n);
        double phase=0;
        for(int i=0;i<n;i++){
            double t=i/(double)n;
            double freq=kind switch{
                "door"=>295-164*t+20*Math.Sin(t*19),
                "gift"=>t<.3?587:t<.6?740:880,
                _=>590+280*Math.Sin(t*6)-150*t
            };
            phase+=2*Math.PI*freq/rate;
            double envelope=Math.Sin(Math.PI*t)*Math.Exp(-2*t);
            if(kind=="pet")envelope*=.62+.38*Math.Cos(4*Math.PI*(t-.21));
            writer.Write((short)(10500*envelope*(Math.Sin(phase)+.24*Math.Sin(phase*2))));
        }
        Quiet();
        try{
            player=new SoundPlayer(new MemoryStream(VolumeWave(buffer.ToArray())));
            player.Load();player.Play();
        }catch(InvalidOperationException){Quiet();}
    }
}
