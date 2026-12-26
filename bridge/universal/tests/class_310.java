package net.minecraft;
import java.net.*;
import java.util.concurrent.*;
public final class class_310 implements Executor {
    public static class_310 method_1551(){return new class_310();}
    public class_1132 method_1576(){return new class_1132();}
    public void execute(Runnable r){r.run();}
    public static class class_1132{
        public boolean method_3763(eighttoone.lan.TestInvite.GameType mode,boolean allow,int port)throws Exception{
            listener=new ServerSocket(port,1,InetAddress.getLoopbackAddress());return true;
        }
        static ServerSocket listener;
    }
}
