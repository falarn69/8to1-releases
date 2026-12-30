using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using DataChannelDotnet;
using DataChannelDotnet.Data;
using DataChannelDotnet.Impl;
namespace LauncherLab;

internal sealed class DirectSignal : IDisposable
{
    readonly ClientWebSocket ws=new();
    readonly string topic;
    readonly byte[] key;
    int serial;
    readonly SemaphoreSlim sending=new(1,1);
    readonly byte[] buffer=new byte[65536];
    readonly CancellationTokenSource lifetime=new();
    async Task Heartbeat()
    {
        try
        {
            using var timer=new PeriodicTimer(TimeSpan.FromSeconds(15));
            while(await timer.WaitForNextTickAsync(lifetime.Token))
                await Write("heartbeat",new{},lifetime.Token);
        }
        catch(OperationCanceledException){}
        catch(Exception){ws.Abort();}
    }
    public DirectSignal(string secret){
        key=Convert.FromHexString(secret);
        if(key.Length!=32)throw new InvalidDataException();
        topic="realtime:direct-"+Convert.ToHexString(SHA256.HashData(key));
    }
    async Task Write(string name,object payload,CancellationToken ct)
    {
        await sending.WaitAsync(ct);
        try
        {
            var request=new{topic=name=="heartbeat"?"phoenix":topic,@event=name,payload,@ref=(++serial).ToString()};
            await ws.SendAsync(new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(request)),WebSocketMessageType.Text,true,ct);
        }
        finally {sending.Release();}
    }
    async Task<JsonElement> Read(CancellationToken ct){
        var b=buffer;int n=0;
        while(n<b.Length){
            var r=await ws.ReceiveAsync(new ArraySegment<byte>(b,n,b.Length-n),ct);
            if(r.MessageType!=WebSocketMessageType.Text)throw new IOException();
            n+=r.Count;
            if(r.EndOfMessage)return JsonSerializer.Deserialize<JsonElement>(b.AsSpan(0,n));
        }
        throw new InvalidDataException();
    }
    public async Task Join(string project,string publishable,CancellationToken ct){
        await ws.ConnectAsync(new Uri($"wss://{project}.supabase.co/realtime/v1/websocket?apikey={publishable}&vsn=1.0.0"),ct);
        await Write("phx_join",new{config=new{broadcast=new{ack=true,self=false},presence=new{enabled=false},postgres_changes=Array.Empty<object>(),@private=false}},ct);
        var reply=await Read(ct);
        if(reply.GetProperty("payload").GetProperty("status").GetString()!="ok")throw new IOException("Realtime");
        _=Heartbeat();
    }
    public Task Send(string kind,string sdp,CancellationToken ct){
        var plain=Encoding.UTF8.GetBytes(sdp);
        var nonce=RandomNumberGenerator.GetBytes(12);
        var data=new byte[plain.Length];var tag=new byte[16];
        using var aes=new AesGcm(key,16);
        aes.Encrypt(nonce,plain,data,tag,Encoding.UTF8.GetBytes(kind));
        return Write("broadcast",new{type="broadcast",@event=kind,payload=new{nonce,data,tag}},ct);
    }
    public async Task<string> Wait(string kind,CancellationToken ct){
        while(true){
            var msg=await Read(ct);
            if(msg.GetProperty("event").GetString()=="broadcast"&&msg.GetProperty("topic").GetString()==topic){
                var p=msg.GetProperty("payload");
                if(p.GetProperty("event").GetString()==kind){
                    var val=p.GetProperty("payload");
                    var data=val.GetProperty("data").GetBytesFromBase64();
                    var plain=new byte[data.Length];
                    using var aes=new AesGcm(key,16);
                    aes.Decrypt(val.GetProperty("nonce").GetBytesFromBase64(),data,val.GetProperty("tag").GetBytesFromBase64(),plain,Encoding.UTF8.GetBytes(kind));
                    return Encoding.UTF8.GetString(plain);
                }
            }

        }
    }
    public void Dispose(){lifetime.Cancel();ws.Dispose();}
}

internal sealed class PeerLeftException : IOException { }

internal sealed class DirectPipe : IDisposable, IWorldLink
{
    readonly IRtcPeerConnection pc;
    readonly TaskCompletionSource<IRtcDataChannel> opened=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly Channel<byte[]> queue=Channel.CreateBounded<byte[]>(512);
    readonly CancellationTokenSource ended=new();
    int attached;
    readonly TaskCompletionSource<bool> incoming=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task WaitClient(CancellationToken ct)=>WhileConnected(token=>incoming.Task.WaitAsync(token),ct);

    public Task<TcpClient> AcceptGame(TcpListener listener,CancellationToken ct)
        =>WhileConnected(token=>LoginListener.Accept(listener,token),ct);

    async Task<T> WhileConnected<T>(Func<CancellationToken,Task<T>> action,CancellationToken ct)
    {
        using var waiting=CancellationTokenSource.CreateLinkedTokenSource(ct,ended.Token);
        try { return await action(waiting.Token); }
        catch(OperationCanceledException) when(ended.IsCancellationRequested&&!ct.IsCancellationRequested)
        {
            throw new PeerLeftException();
        }
    }
    public async Task ClientReady(CancellationToken ct)=>(await opened.Task.WaitAsync(ct)).Send(new byte[]{2});
    readonly SemaphoreSlim credit=new(64,64);
    public DirectPipe(bool stun=true){
        pc=new RtcPeerConnection(new RtcPeerConfiguration{IceServers=stun?["stun:stun.l.google.com:19302","stun:stun.cloudflare.com:3478"]:[],MaxMessageSize=32768});
        pc.OnDataChannel+=(_,dc)=>Attach(dc);
    }
    void Attach(IRtcDataChannel dc){
        if(dc.Label!="8to1"||Interlocked.Exchange(ref attached,1)!=0)return;
        dc.OnOpen+=c=>opened.TrySetResult(c);
        dc.OnClose+=_=>ended.Cancel();
        dc.OnError+=(_,_)=>ended.Cancel();
        dc.OnBinaryReceivedSafe+=(_,e)=>{
            if(e.Data.Length==1&&e.Data[0]==2){incoming.TrySetResult(true);return;} if(e.Data.Length==1&&e.Data[0]==0){
                try{credit.Release();}catch(SemaphoreFullException){ended.Cancel();}
            }else if(e.Data.Length<2||e.Data[0]!=1||!queue.Writer.TryWrite(e.Data[1..].ToArray()))ended.Cancel();
        };
        if(dc.IsOpen)opened.TrySetResult(dc);
    }
    public async Task<string> Describe(string? offer,CancellationToken ct){
        if(offer==null)Attach(pc.CreateDataChannel(new RtcCreateDataChannelArgs{Label="8to1"}));
        else pc.SetRemoteDescription(new RtcDescription{Sdp=offer,Type=RtcDescriptionType.Offer});
        while((int)pc.GatheringState!=2)await Task.Delay(50,ct);
        return pc.LocalDescription??throw new IOException();
    }
    public void Answer(string answer)=>pc.SetRemoteDescription(new RtcDescription{Sdp=answer,Type=RtcDescriptionType.Answer});
    public async Task Ready(CancellationToken ct)
    {
        using var waiting=CancellationTokenSource.CreateLinkedTokenSource(ct,ended.Token);
        await opened.Task.WaitAsync(waiting.Token);
        waiting.Token.ThrowIfCancellationRequested();
    }
    public async Task Pump(TcpClient socket,CancellationToken ct){
        using var life=CancellationTokenSource.CreateLinkedTokenSource(ended.Token,ct);
        var token=life.Token;
        var dc=await opened.Task.WaitAsync(token);
        var stream=socket.GetStream();
        async Task Incoming(){
            await foreach(var data in queue.Reader.ReadAllAsync(token)){
                await stream.WriteAsync(data,token);
                dc.Send(new byte[]{0});
            }
        }
        async Task Outgoing(){
            var buf=new byte[16385];buf[0]=1;
            while(true){
                await credit.WaitAsync(token);
                int n=await stream.ReadAsync(buf.AsMemory(1),token);
                if(n==0)return;
                dc.Send(buf.AsSpan(0,n+1));
            }
        }
        var a=Incoming();var b=Outgoing();
        await Task.WhenAny(a,b);
        life.Cancel();
        try{await Task.WhenAll(a,b);}catch(OperationCanceledException){}
    }
    public void Dispose(){ended.Cancel();pc.Dispose();}
}
