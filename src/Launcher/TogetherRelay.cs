using System.IO;
using System.Net.Sockets;

namespace LauncherLab;

internal interface IWorldLink
{
    Task WaitClient(CancellationToken ct);
    Task<TcpClient> AcceptGame(TcpListener listener,CancellationToken ct);
    Task ClientReady(CancellationToken ct);
    Task Pump(TcpClient socket,CancellationToken ct);
}

// One invitation, one pair of players. The launcher retains ownership of both TCP endpoints.
internal sealed class TogetherRelay(DirectSignal signal,bool host) : IWorldLink
{
    internal static async Task<IWorldLink> SelectRoute(DirectPipe rtc,DirectSignal signal,bool host,
        bool hasDescription,CancellationToken ct,int waitMs=10500)
    {
        bool direct=hasDescription;
        if(direct)
        {
            using var wait=CancellationTokenSource.CreateLinkedTokenSource(ct);
            wait.CancelAfter(waitMs);
            try {await rtc.Ready(wait.Token);}
            catch(OperationCanceledException) when(!ct.IsCancellationRequested){direct=false;}
        }
        if(host)
        {
            var peer=await signal.Wait("route-guest",ct);
            direct=direct&&peer=="direct";
            await signal.Send("route-host",direct?"direct":"relay",ct);
        }
        else
        {
            await signal.Send("route-guest",direct?"direct":"relay",ct);
            direct=await signal.Wait("route-host",ct)=="direct";
        }
        return direct?rtc:new TogetherRelay(signal,host);
    }

    const int PacketLimit=18000;
    const long ByteLimit=64L*1024*1024;
    internal const string LimitMessage="Лимит резерва исчерпан. Попробуйте прямую связь или Steam.";
    public async Task WaitClient(CancellationToken ct)
    {
        if(await signal.Wait("guest-loaded",ct)=="cancel")throw new PeerLeftException();
    }

    public async Task<TcpClient> AcceptGame(TcpListener listener,CancellationToken ct)
    {
        try { return await LoginListener.Accept(listener,ct); }
        catch(OperationCanceledException) when(ct.IsCancellationRequested)
        {
            // The host may still be waiting for Minecraft to start.
            using var deadline=new CancellationTokenSource(1500);
            try { await signal.Send("guest-loaded","cancel",deadline.Token); }
            catch(Exception e) when(e is IOException or OperationCanceledException or System.Net.WebSockets.WebSocketException) {}
            throw;
        }
    }
    public async Task ClientReady(CancellationToken ct)
    {
        await signal.Send("guest-loaded","",ct);
        await signal.Wait("world-open",ct);
    }

    public async Task Pump(TcpClient socket,CancellationToken ct)
    {
        using var lifetime=CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token=lifetime.Token;
        if(host)await signal.Send("world-open","",token);
        var stream=socket.GetStream();
        async Task Upload()
        {
            var buffer=new byte[20480];
            long total=0;
            for(int sequence=0;sequence<PacketLimit;sequence++)
            {
                int count=await stream.ReadAsync(buffer,token);
                if(count==0)
                {
                    await signal.Send(host?"world":"player",sequence+"|",token);
                    return;
                }
                // Coalesce small writes to keep the shared broadcast rate bounded.
                await Task.Delay(65,token);
                while(count<buffer.Length && stream.DataAvailable)
                {
                    int n=await stream.ReadAsync(buffer.AsMemory(count),token);
                    if(n==0)break;
                    count+=n;
                }
                total+=count;
                if(total>ByteLimit)break;
                await signal.Send(host?"world":"player",sequence+"|"+Convert.ToBase64String(buffer,0,count),token);
            }
            throw new IOException(LimitMessage);
        }
        async Task Download()
        {
            long total=0;
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            for(int sequence=0;sequence<PacketLimit;sequence++)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(55));
                string data=await signal.Wait(host?"player":"world",timeout.Token);
                string prefix=sequence+"|";
                if(!data.StartsWith(prefix,StringComparison.Ordinal))throw new IOException("Пропуск данных в резервном канале.");
                if(data.Length==prefix.Length)return;
                byte[] bytes=Convert.FromBase64String(data[prefix.Length..]);
                total+=bytes.Length;
                if(bytes.Length>20480||total>ByteLimit)break;
                await stream.WriteAsync(bytes,token);
            }
            throw new IOException(LimitMessage);
        }
        var tasks=new[]{Upload(),Download()};
        var first=await Task.WhenAny(tasks);
        lifetime.Cancel();
        try {await Task.WhenAll(tasks);}catch(OperationCanceledException) when(first.IsCompletedSuccessfully){}
    }
}