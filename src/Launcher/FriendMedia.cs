using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Net.Sockets;

namespace LauncherLab;
public partial class MainWindow
{
    async Task CountTogether(Guid bond,DirectPipe pipe,TcpClient socket,CancellationToken ct){
        var watch=System.Diagnostics.Stopwatch.StartNew();
        try{await pipe.Pump(socket,ct);}
        finally{
            if(watch.Elapsed.TotalSeconds>=30){
                var key=bond.ToString();
                cfg.TogetherSeconds[key]=cfg.TogetherSeconds.GetValueOrDefault(key)+(long)watch.Elapsed.TotalSeconds;
                Save();
            }
        }
    }
    static BitmapSource ChatImage(Stream source){
        var image=new BitmapImage();
        image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
        image.StreamSource=source;image.DecodePixelWidth=800;
        image.EndInit();image.Freeze();
        if(image.PixelHeight>1800)throw new IOException("Слишком высокий снимок.");
        return image;
    }
    void ShowShot(byte[] data,Action? send=null){
        if(data.Length<12||data.Length>135000||data[0]!=255||data[1]!=216)throw new IOException("Неверное изображение.");
        using var stream=new MemoryStream(data);
        var source=ChatImage(stream);
        var d=Dialog(send==null?"Снимок игры":"Отправить этот снимок?",820);
        d.Children.Add(new Image{Source=source,Width=740,Height=335,Stretch=Stretch.Uniform});
        var tools=Line(ActionButton("Закрыть",Dismiss));
        if(send!=null){
            d.Children.Add(Gap(Explain("Проверь, что в кадре нет личных данных или адреса сервера."),0,8));
            tools.Children.Add(Gap(ActionButton("Отправить",send,true),8));
        }
        d.Children.Add(Gap(tools,0,10));
    }
    void ChooseShot(Action<string> submit){
        var folder=cfg.Packs.FirstOrDefault(x=>x.Id==playingPack)?.Folder??ActivePack?.Folder;
        var pick=new Microsoft.Win32.OpenFileDialog{Title="Выбери скриншот Minecraft",Filter="Снимки Minecraft|*.png;*.jpg;*.jpeg",Multiselect=false};
        if(folder!=null&&Directory.Exists(Path.Combine(folder,"screenshots")))pick.InitialDirectory=Path.Combine(folder,"screenshots");
        if(pick.ShowDialog(this)!=true)return;
        try{
            using var src=File.OpenRead(pick.FileName);
            if(src.Length>24000000)throw new IOException();
            var img=ChatImage(src);
            foreach(var q in new[]{80,57,32}){
                using var buffer=new MemoryStream();
                var encoder=new JpegBitmapEncoder{QualityLevel=q};
                encoder.Frames.Add(BitmapFrame.Create(new WriteableBitmap(img)));
                encoder.Save(buffer);
                if(buffer.Length>135000)continue;
                var data=buffer.ToArray();
                ShowShot(data,()=>submit(Convert.ToBase64String(data)));return;
            }
        }catch{}
        Notice("Снимок","Выбери другой PNG или JPEG размером до 24 МБ.");
    }
    void FoxGift(Action<int> submit){
        var d=Dialog("Подарок для лисы",690);
        d.Children.Add(Explain("Можно дарить копии 7 украшений первой коллекции."));
        var list=List(d,235);
        for(int i=0;i<Math.Min(7,things.Length);i++){
            int index=i;
            if(cfg.Fox.Finds[i]>0)list.Children.Add(Gap(ActionButton("Подарить   /   "+things[i],()=>submit(index)),0,6));
        }
        if(list.Children.Count==0)list.Children.Add(Explain("Открой первый подарок в домике лисы после 30 минут игры."));
        d.Children.Add(ActionButton("Назад",Dismiss));
    }
    void ReceiveGift(string payload,bool mine){
        if(!int.TryParse(payload,out var index)||index<0||index>=things.Length)throw new IOException("Некорректный подарок.");
        var d=Dialog("Лисья почта",610);
        d.Children.Add(Type(things[index],24,accent));
        if(mine||cfg.Fox.Finds[index]>0)d.Children.Add(Explain(mine?"Ты отправил подарок.":"У тебя уже есть это украшение."));
        else d.Children.Add(Gap(ActionButton("Добавить в коллекцию",()=>{
            cfg.Fox.Finds[index]=Math.Max(1,cfg.Fox.Finds[index]);Save();Dismiss();FoxHouse();
        },true),0,12));
        d.Children.Add(Gap(ActionButton("Закрыть",Dismiss),0,10));
    }
}
