package launcher.fox;
import java.net.ServerSocket;
import java.nio.file.*;
import java.util.concurrent.*;
import net.fabricmc.api.ClientModInitializer;

public final class WorldInvite implements ClientModInitializer {
    public void onInitializeClient() {
        String key=System.getenv("EIGHTTOONE_INVITE"), root=System.getenv("EIGHTTOONE_TMP");
        if(root==null || key==null || !key.matches("[a-f0-9]{32}")) return;
        Path dir=Path.of(root,"8to1-"+key);
        Thread worker=new Thread(()->poll(dir),"8to1 invites");
        worker.setDaemon(true);
        worker.start();
    }
    private static void poll(Path dir) {
        Path request=dir.resolve("request");
        while(true) try {
            Thread.sleep(250);
            if(!Files.isRegularFile(request,LinkOption.NOFOLLOW_LINKS)||Files.isSymbolicLink(dir)||Files.size(request)!=32)continue;
            String id=Files.readString(request);
            if(!id.matches("[a-f0-9]{32}"))continue;
            Files.delete(request);
            Path reply=dir.resolve(id);
            long deadline=System.nanoTime()+TimeUnit.SECONDS.toNanos(7);
            Class<?> mc=Class.forName("net.minecraft.client.Minecraft");
            Object client=mc.getMethod("getInstance").invoke(null);
            ((Executor)client).execute(()->{
                if(System.nanoTime()>deadline||!Files.isDirectory(dir,LinkOption.NOFOLLOW_LINKS))return;
                String result;
                try {
                    Object server=mc.getMethod("getSingleplayerServer").invoke(client);
                    result=server==null?"NO_WORLD":open(server);
                }catch(Exception e){result="ERROR";e.printStackTrace();}
                try{
                    Path tmp=dir.resolve(id+".tmp");
                    Files.writeString(tmp,result,StandardOpenOption.CREATE_NEW);
                    Files.move(tmp,reply,StandardCopyOption.ATOMIC_MOVE);
                }catch(Exception ignored){}
            });
        }catch(InterruptedException e){return;}catch(Exception e){e.printStackTrace();}
    }
    static String open(Object server)throws Exception{
        Class<?> type=server.getClass();
        if(!(boolean)type.getMethod("isRunning").invoke(server))return "NO_WORLD";
        if((boolean)type.getMethod("isPublished").invoke(server))
            return type.getMethod("getPort").invoke(server).toString();
        int port;
        try(ServerSocket s=new ServerSocket(0)){port=s.getLocalPort();}
        Class<?> scope=Class.forName("net.minecraft.server.MinecraftServer$MultiplayerScope");
        boolean ok=(boolean)type.getMethod("publishServer",scope,boolean.class,int.class)
            .invoke(server,scope.getField("LAN").get(null),false,port);
        return ok?String.valueOf(port):"ERROR";
    }
}
