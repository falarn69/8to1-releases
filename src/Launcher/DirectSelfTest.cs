using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace LauncherLab;

internal static class DirectSelfTest
{
    internal static async Task Relay(CancellationToken ct)
    {
        string secret=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var a=new DirectSignal(secret);
        using var b=new DirectSignal(secret);
        var config=Social.Production;
        await Task.WhenAll(a.Join(config.Reference,config.Key,ct),b.Join(config.Reference,config.Key,ct));
        using var leftRtc=new DirectPipe(false);
        using var rightRtc=new DirectPipe(false);
        var paths=await Task.WhenAll(TogetherRelay.SelectRoute(leftRtc,a,true,true,ct,200),
            TogetherRelay.SelectRoute(rightRtc,b,false,true,ct,200));
        var host=paths[0];
        var guest=paths[1];
        if(host is not TogetherRelay || guest is not TogetherRelay)throw new InvalidOperationException("Fallback");
        using var server=new TcpListener(IPAddress.Loopback,0);
        server.Start();
        using(var cancel=new CancellationTokenSource())
        {
            var pending=guest.AcceptGame(server,cancel.Token);
            cancel.Cancel();
            try { using var unexpected=await pending;throw new InvalidOperationException("Unexpected game"); }
            catch(OperationCanceledException) when(cancel.IsCancellationRequested) {}
            try { await host.WaitClient(ct);throw new InvalidOperationException("Missed cancellation"); }
            catch(PeerLeftException) {}
        }
        using var left=new TcpClient();
        using var right=new TcpClient();
        await left.ConnectAsync((IPEndPoint)server.LocalEndpoint,ct);
        using var first=await server.AcceptTcpClientAsync(ct);
        await right.ConnectAsync((IPEndPoint)server.LocalEndpoint,ct);
        using var second=await server.AcceptTcpClientAsync(ct);
        var ready=guest.ClientReady(ct);
        await host.WaitClient(ct);
        var send=host.Pump(first,ct);
        await ready;
        var receive=guest.Pump(second,ct);
        async Task Transfer(TcpClient writer,TcpClient reader)
        {
            var bytes=RandomNumberGenerator.GetBytes(62500);
            var result=new byte[bytes.Length];
            await writer.GetStream().WriteAsync(bytes,ct);
            await reader.GetStream().ReadExactlyAsync(result,ct);
            if(!bytes.SequenceEqual(result))throw new InvalidOperationException();
        }
        await Task.WhenAll(Transfer(left,right),Transfer(right,left));
        left.Client.Shutdown(SocketShutdown.Send);
        await Task.WhenAll(send,receive);
    }
    internal static async Task EarlyDisconnect(CancellationToken ct)
    {
        using var host=new DirectPipe(false);
        Task waiting;
        using(var guest=new DirectPipe(false))
        {
            var offer=await host.Describe(null,ct);
            host.Answer(await guest.Describe(offer,ct));
            await Task.WhenAll(host.Ready(ct),guest.Ready(ct));
            waiting=host.WaitClient(ct);
        }
        try { await waiting.WaitAsync(TimeSpan.FromSeconds(6),ct); }
        catch(PeerLeftException){return;}
        throw new InvalidOperationException("Expected disconnect before login");
    }

    internal static async Task Run(CancellationToken ct)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var host = new DirectPipe(false);
        using var guest = new DirectPipe(false);
        var offer = await host.Describe(null, ct);
        host.Answer(await guest.Describe(offer, ct));
        await Task.WhenAll(host.Ready(ct), guest.Ready(ct));

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        if (!WorldPort.Owned(Environment.ProcessId,endpoint.Port) || WorldPort.Owned(-1,endpoint.Port))
            throw new InvalidOperationException();
        var login=guest.AcceptGame(listener,ct);
        using(var probe=new TcpClient())await probe.ConnectAsync(endpoint,ct);
        byte[] frame=[8,0,0xD4,2,1,65,99,221,1];
        using(var ping=new TcpClient()){
            await ping.ConnectAsync(endpoint,ct);
            await ping.GetStream().WriteAsync(frame,ct);
        }
        using var first = new TcpClient();
        using var second = new TcpClient();
        await first.ConnectAsync(endpoint, ct);
        frame[^1]=2;
        await first.GetStream().WriteAsync(frame.AsMemory(0,3),ct);
        await Task.Delay(70,ct);
        await first.GetStream().WriteAsync(frame.AsMemory(3),ct);
        using var left=await login;
        byte[] actual=new byte[frame.Length];
        await left.GetStream().ReadExactlyAsync(actual,ct);
        if(!actual.SequenceEqual(frame))throw new InvalidOperationException();
        await second.ConnectAsync(endpoint, ct);
        using var right = await listener.AcceptTcpClientAsync(ct);
        await guest.ClientReady(ct);
        await host.WaitClient(ct);
        var a = host.Pump(left,lifetime.Token);
        var b = guest.Pump(right,lifetime.Token);
        async Task Transfer(TcpClient from, TcpClient to)
        {
            var bytes = RandomNumberGenerator.GetBytes(2*1024*1024);
            var received = new byte[bytes.Length];
            await Task.WhenAll(from.GetStream().WriteAsync(bytes,ct).AsTask(),
                to.GetStream().ReadExactlyAsync(received,ct).AsTask());
            if (!bytes.SequenceEqual(received)) throw new InvalidOperationException();
        }
        try { await Task.WhenAll(Transfer(first,second),Transfer(second,first)); }
        finally { lifetime.Cancel(); await Task.WhenAll(a,b); }
    }
}
