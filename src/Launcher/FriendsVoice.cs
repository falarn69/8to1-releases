using NAudio.Wave;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    const string VoiceTitle="Голосовое 8to1";
    const string VoicePrefix="8to1-pcm-1:";
    const int VoiceRate=16000;
    const int MaxVoice=VoiceRate*8;

    // Only unsigned PCM samples cross the wire. Always construct a fresh WAV header locally.
    static MemoryStream VoiceWave(byte[] samples)
    {
        if(samples.Length is <1600 or >MaxVoice)throw new InvalidDataException("Не удалось прочитать запись.");
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.ASCII,true))
        {
            writer.Write("RIFF"u8);writer.Write(36+samples.Length);writer.Write("WAVEfmt "u8);
            writer.Write(16);writer.Write((short)1);writer.Write((short)1);
            writer.Write(VoiceRate);writer.Write(VoiceRate);writer.Write((short)1);writer.Write((short)8);
            writer.Write("data"u8);writer.Write(samples.Length);writer.Write(samples);
        }
        stream.Position=0;
        return stream;
    }

    void VoicePanel(string name,Action<string>? send,byte[]? audio=null)
    {
        var body=Dialog("Голосовое сообщение   /   "+name,740);
        var status=Explain("");
        body.Children.Add(status);
        var actions=Line();
        body.Children.Add(Gap(actions,0,18));
        WaveInEvent? recorder=null;
        SoundPlayer? preview=null;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        var started=DateTime.UtcNow;
        bool closed=false;
        void Draw()
        {
            actions.Children.Clear();
            if(audio==null)
                status.Text="До 8 секунд. Запись можно прослушать перед отправкой. Голосовые и снимки используют общий лимит медиа.";
            else
            {
                status.Text=$"Длительность   /   {audio.Length/(double)VoiceRate:0.0} с";
                actions.Children.Add(ActionButton("Слушать",()=>{
                    try
                    {
                        preview?.Stop();preview?.Dispose();
                        preview=new SoundPlayer(VoiceWave(audio));preview.Play();
                    }
                    catch{status.Text="Не удалось воспроизвести запись.";}
                }));
                if(send!=null)actions.Children.Add(Gap(ActionButton("Отправить",()=>send(VoicePrefix+Convert.ToBase64String(audio)),true),6));
            }
            if(send!=null)actions.Children.Add(Gap(ActionButton(audio==null?"Записать":"Заново",Start,audio==null),6));
            actions.Children.Add(Gap(ActionButton("Закрыть",Dismiss),6));
        }
        void Stop()
        {
            timer.Stop();
            recorder?.StopRecording();
        }
        void Start()
        {
            if(recorder!=null)return;
            preview?.Stop();
            try
            {
                var raw=new MemoryStream(MaxVoice);
                var input=new WaveInEvent{WaveFormat=new WaveFormat(VoiceRate,16,1),BufferMilliseconds=100};
                recorder=input;
                input.DataAvailable+=(_,e)=>{
                    for(int i=1;i<e.BytesRecorded&&raw.Length<MaxVoice;i+=2)
                        raw.WriteByte((byte)(e.Buffer[i]^128));
                };
                input.RecordingStopped+=(_,e)=>Dispatcher.InvokeAsync(()=>{
                    timer.Stop();input.Dispose();recorder=null;
                    if(closed)return;
                    if(e.Exception==null && raw.Length>=1600)audio=raw.ToArray();
                    Draw();
                    if(e.Exception!=null||raw.Length<1600)status.Text="Запись не получена. Проверь микрофон и доступ Windows.";
                });
                input.StartRecording();
                started=DateTime.UtcNow;
                status.Text="Идёт запись…";
                actions.Children.Clear();
                actions.Children.Add(ActionButton("Стоп",Stop,true));
                timer.Start();
            }
            catch
            {
                recorder?.Dispose();recorder=null;
                Draw();status.Text="Не удалось открыть микрофон. Проверь доступ в Windows.";
            }
        }
        timer.Tick+=(_,_)=>{
            double seconds=(DateTime.UtcNow-started).TotalSeconds;
            status.Text=$"Идёт запись   /   {seconds:0.0} из 8 с";
            if(seconds>=8)Stop();
        };
        body.Unloaded+=(_,_)=>{closed=true;Stop();preview?.Stop();preview?.Dispose();};
        Draw();
    }
}