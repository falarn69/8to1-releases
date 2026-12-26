using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace LauncherLab;

internal static class DirectSelfTest
{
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
        var login=LoginListener.Accept(listener,ct);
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
