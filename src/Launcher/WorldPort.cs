using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal static class WorldPort
{
    [DllImport("iphlpapi.dll")]
    static extern uint GetExtendedTcpTable(IntPtr table,ref int length,bool sort,int family,int type,int reserved);
    public static bool Owned(int pid,int port){
        foreach(var family in new[]{2,23}){
            int length=0;
            GetExtendedTcpTable(IntPtr.Zero,ref length,false,family,3,0);
            if(length<4)continue;
            var ptr=Marshal.AllocHGlobal(length);
            try{
                if(GetExtendedTcpTable(ptr,ref length,false,family,3,0)!=0)continue;
                int size=family==2?24:56;
                for(int i=0;i<Marshal.ReadInt32(ptr)&&i<(length-4)/size;i++){
                    var row=ptr+4+i*size;
                    var offset=family==2?8:20;
                    if(Marshal.ReadInt32(row,size-4)==pid&&Marshal.ReadByte(row,offset)*256+Marshal.ReadByte(row,offset+1)==port)return true;
                }
            }finally{Marshal.FreeHGlobal(ptr);}
        }
        return false;
    }
    public static int Find(string folder,int pid,DateTime since){
        string path=Path.Combine(folder,"logs","latest.log");
        if(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<since)return 0;
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        stream.Position=Math.Max(0,stream.Length-524288);
        using var reader=new StreamReader(stream);
        int port=0;
        while(reader.ReadLine() is {} line){
            if(line.Contains("Stopping server")||line.Contains("Starting integrated minecraft server"))port=0;
            var match=Regex.Match(line,@"\[(?:Client thread|Render thread|Server thread)/INFO\](?: \[[^\]]+\])?: (?:Started on |Started serving on |\[CHAT\] Local game hosted on port )(\d{1,5})\s*$");
            if(match.Success)port=int.Parse(match.Groups[1].Value);
        }
        return port>0&&Owned(pid,port)?port:0;
    }
}
