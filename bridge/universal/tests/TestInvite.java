package eighttoone.lan;
import java.net.*;
import java.util.concurrent.*;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;
public final class TestInvite {
    public enum GameType {SURVIVAL}
    public enum MultiplayerScope {OFF, LAN}
    public static class Old {
        public String func_71206_a(GameType t,boolean op){if(op||t!=GameType.SURVIVAL)throw new AssertionError();return "33445";}
    }
    public static class Modern {
        public boolean method_3763(GameType t,boolean op,int port){return !op&&port>0&&t==GameType.SURVIVAL;}
    }
    public static class Current {
        public boolean publishServer(MultiplayerScope t,boolean op,int port){return !op&&port>0&&t==MultiplayerScope.LAN;}
    }
    public static class Existing {
        public boolean isPublished(){return true;}
        public int getPort(){return 42123;}
    }
    static void check(boolean b){if(!b)throw new AssertionError();}
    public static void main(String[] args)throws Exception{
        check(Invite.open(null).equals("NO_WORLD"));
        check(Invite.open(new Old()).equals("33445"));
        check(Invite.open(new Existing()).equals("42123"));
        check(Invite.open(new Object()).equals("UNSUPPORTED"));
        for(Object server:new Object[]{new Modern(),new Current()}){
            String a=Invite.open(server);
            check(Integer.parseInt(a)>0&&a.equals(Invite.open(server)));
        }
        Invite.start();
        Path dir=Files.createDirectory(Paths.get(System.getenv("EIGHTTOONE_TMP"),"8to1-"+System.getenv("EIGHTTOONE_INVITE")));
        String id="acbdacbdacbdacbdacbdacbdacbdacbd";
        Files.write(dir.resolve("request"),id.getBytes(StandardCharsets.US_ASCII));
        for(int i=0;i<60&&!Files.exists(dir.resolve(id));i++)Thread.sleep(100);
        int p=Integer.parseInt(new String(Files.readAllBytes(dir.resolve(id)),StandardCharsets.US_ASCII));
        try(Socket s=new Socket(InetAddress.getLoopbackAddress(),p)){check(s.isConnected());}
        System.out.println("PASS: LAN method signatures, no world, repeat, existing port, request and loopback");
    }
}
