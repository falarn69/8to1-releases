using System.Net.Sockets;

namespace LauncherLab;

internal static class LoginListener
{
    // Peek so the original Java handshake, including Forge metadata, reaches the host unchanged.
    static int VarInt(ReadOnlySpan<byte> bytes,ref int offset){
        int value=0;
        for(int shift=0;shift<=28;shift+=7){
            if(offset>=bytes.Length)return -1;
            byte next=bytes[offset++];
            value|=(next&127)<<shift;
            if(next<128)return value;
        }
        return -2;
    }
    static int Classify(ReadOnlySpan<byte> frame){
        int pos=0;
        int length=VarInt(frame,ref pos);
        if(length==-1)return -1;
        if(length<7||length>4096)return 0;
        int end=pos+length;
        if(end>frame.Length)return -1;
        frame=frame[..end];
        if(VarInt(frame,ref pos)!=0)return 0;
        VarInt(frame,ref pos);
        int hostSize=VarInt(frame,ref pos);
        if(hostSize<0||hostSize>end-pos-3)return 0;
        pos+=hostSize+2;
        int state=VarInt(frame,ref pos);
        return pos==end&&state is 2 or 3?1:0;
    }
    internal static async Task<TcpClient> Accept(TcpListener listener,CancellationToken ct){
        var buffer=new byte[4101];
        while(true){
            var client=await listener.AcceptTcpClientAsync(ct);
            bool keep=false;
            try{
                using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
                limit.CancelAfter(TimeSpan.FromSeconds(4));
                while(true){
                    int n=await client.Client.ReceiveAsync(buffer.AsMemory(),SocketFlags.Peek,limit.Token);
                    if(n==0)break;
                    var state=Classify(buffer.AsSpan(0,n));
                    if(state==0)break;
                    if(state==1){keep=true;return client;}
                    await Task.Delay(20,limit.Token);
                }
            }catch(SocketException){}catch(OperationCanceledException) when(!ct.IsCancellationRequested){}
            finally{if(!keep)client.Dispose();}
        }
    }
}
