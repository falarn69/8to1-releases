using System.Diagnostics;
namespace LauncherLab;

internal sealed class TransferMeter
{
    internal static readonly AsyncLocal<TransferMeter?> Current=new();
    readonly Stopwatch clock=Stopwatch.StartNew();
    TaskCompletionSource? gate;
    long received;
    public bool Paused=>Volatile.Read(ref gate)!=null;
    public void Toggle()
    {
        if(gate==null)
        {
            clock.Stop();
            Volatile.Write(ref gate,new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        }
        else
        {
            clock.Start();
            Interlocked.Exchange(ref gate,null)?.TrySetResult();
        }
    }
    public static Task Wait(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if(Current.Value is {} meter && Volatile.Read(ref meter.gate) is {} source)return source.Task.WaitAsync(ct);
        return Task.CompletedTask;
    }
    public static void Add(long length)
    {
        if(Current.Value is {} meter)Interlocked.Add(ref meter.received,length);
    }
    public string Summary(double percent)
    {
        if(Paused)return "Пауза  /  Текущие файлы могут догрузиться";
        double sec=clock.Elapsed.TotalSeconds;
        long bytes=Interlocked.Read(ref received);
        if(sec<1 || bytes==0)return "";
        double speed=bytes/sec;
        string time="";
        if(percent is >2 and <100)
        {
            double remaining=sec*(100-percent)/percent;
            if(remaining<86400)time=remaining<60?$"   /   Осталось около {Math.Ceiling(remaining)} с":$"   /   Осталось около {Math.Ceiling(remaining/60)} мин";
        }
        return (speed>1048576?$"{speed/1048576:0.0} МБ/с":$"{speed/1024:0} КБ/с")+time;
    }
}
