
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace LauncherLab;

public partial class MainWindow
{
    string ClickFile(bool ok)=>Path.Combine(Path.GetDirectoryName(file)!,ok?"confirm.wav":"click.wav");
    static byte[] ReadClick(string path){
        using var stream=File.OpenRead(path);
        if(stream.Length>8*1024*1024)throw new InvalidDataException("Выбери файл до 8 МБ.");
        using var reader=new BinaryReader(stream);
        static InvalidDataException Format()=>new("Нужен WAV PCM 8, 16, 24 или 32 бит, моно или стерео.");
        if(stream.Length<44||reader.ReadUInt32()!=0x46464952)throw Format();
        reader.ReadUInt32();if(reader.ReadUInt32()!=0x45564157)throw Format();
        int channels=0,hz=0,bits=0,len=0;long offset=0;
        while(stream.Position+8<=stream.Length){
            var tag=reader.ReadUInt32();int size=reader.ReadInt32();
            long end=stream.Position+size;
            if(size<0||end>stream.Length)throw Format();
            if(tag==0x20746d66){
                if(size<16||reader.ReadUInt16()!=1)throw Format();
                channels=reader.ReadUInt16();hz=reader.ReadInt32();reader.ReadInt32();reader.ReadUInt16();bits=reader.ReadUInt16();
            }else if(tag==0x61746164){offset=stream.Position;len=size;}
            stream.Position=end+(size&1);
        }
        if(channels is not (1 or 2)||hz is <8000 or >192000||bits is not (8 or 16 or 24 or 32)||len<=0)throw Format();
        int stride=channels*bits/8;
        if(len%stride!=0)throw Format();
        if(len/stride>hz*3)throw new InvalidDataException("Выбери звук не длиннее 3 секунд.");
        int n=len/(bits/8);
        using var output=new MemoryStream();
        using var write=new BinaryWriter(output);
        write.Write("RIFF"u8);write.Write(36+n*2);write.Write("WAVEfmt "u8);write.Write(16);write.Write((short)1);
        write.Write((short)channels);write.Write(hz);write.Write(hz*channels*2);write.Write((short)(2*channels));write.Write((short)16);
        write.Write("data"u8);write.Write(n*2);
        stream.Position=offset;
        for(int i=0;i<n;i++){
            if(bits==8)write.Write((short)((reader.ReadByte()-128)*256));
            else{for(int j=16;j<bits;j+=8)reader.ReadByte();write.Write(reader.ReadInt16());}
        }
        return output.ToArray();
    }
    void MySounds(){
        var dialog=Dialog("Свои звуки",742);
        var status=Explain("WAV до 3 секунд. Оригиналы останутся на месте.",muted);
        dialog.Children.Add(status);
        foreach(bool ok in new[]{false,true}){
            string key=ok?"my-confirm":"my-click";
            string? name=ok?cfg.ConfirmName:cfg.ClickName;
            bool exists=File.Exists(ClickFile(ok));
            var title=Text(ok?"Подтверждение":"Нажатие",16,ink);title.Width=206;
            var caption=Text(exists?name??"Свой звук":"Стандартный",16,muted);caption.Width=206;caption.ToolTip=caption.Text;
            var labels=new System.Windows.Controls.StackPanel();labels.Children.Add(title);labels.Children.Add(Gap(caption,0,4));
            void Enable(bool value){if(ok)cfg.MyConfirm=value;else cfg.MyClick=value;}
            void Preview(){
                if(cfg.Tone==0||cfg.Volume<=0){status.Text="Звук выключен. Включи громкость в настройках.";return;}
                Sound(ok);
            }
            var add=ActionButton(exists?"Заменить":"Добавить",()=>{
                var picker=new OpenFileDialog{Filter="WAV (*.wav)|*.wav",CheckFileExists=true};
                if(picker.ShowDialog(this)!=true)return;
                try{
                    var clip=ReadClick(picker.FileName);
                    string target=ClickFile(ok);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{File.WriteAllBytes(tmp,clip);File.Move(tmp,target,true);}
                    finally{if(File.Exists(tmp))File.Delete(tmp);}
                    clips[key]=clip;Enable(true);
                    if(ok)cfg.ConfirmName=picker.SafeFileName;else cfg.ClickName=picker.SafeFileName;
                    Save();MySounds();Sound(ok);
                }catch(Exception e){status.Text=e is InvalidDataException?e.Message:"Не удалось прочитать или сохранить звук.";}
            });
            bool active=exists&&(ok?cfg.MyConfirm:cfg.MyClick);
            var use=ActionButton(active?"Сбросить":"Применить",()=>{Enable(!active);Save();MySounds();Sound(ok);},!active);
            add.Width=148;use.Width=148;use.IsEnabled=exists;
            var play=ButtonFor(Text("Слушать",16,ink),Preview,"Слушать",surface,false);
            play.Width=138;play.Height=44;
            dialog.Children.Add(Gap(Line(labels,add,Gap(play,8),Gap(use,8)),0,24));
        }
        dialog.Children.Add(Gap(Explain("«Слушать» проиграет активный звук. Сброс вернёт встроенный вариант, сохранив импортированный файл.",muted),0,20));
        dialog.Children.Add(Gap(ActionButton("Готово",()=>Go(4),true),0,18));
    }
}
