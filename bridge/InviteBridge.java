package launcherlab;

import java.net.*;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;
import java.lang.reflect.Field;
import net.minecraftforge.common.MinecraftForge;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.fml.common.event.FMLInitializationEvent;
import net.minecraftforge.fml.common.eventhandler.SubscribeEvent;
import net.minecraftforge.fml.common.gameevent.TickEvent;

@Mod(modid="eighttooneinvite", name="8to1 Invite", version="1.0", clientSideOnly=true, acceptableRemoteVersions="*")
public final class InviteBridge {
    private Object opened;
    private int port, ticks;
    private Path dir;
    @Mod.EventHandler public void start(FMLInitializationEvent event) {
        String id=System.getenv("EIGHTTOONE_INVITE");
        if(id==null || !id.matches("[0-9a-f]{32}"))return;
        dir=Paths.get(System.getenv("EIGHTTOONE_TMP"),"8to1-"+id);
        MinecraftForge.EVENT_BUS.register(this);
    }
    @SubscribeEvent public void onTick(TickEvent.ClientTickEvent event){
        if(event.phase!=TickEvent.Phase.END || ++ticks%5!=0)return;
        Path req=dir.resolve("request");
        if(!Files.isRegularFile(req,LinkOption.NOFOLLOW_LINKS))return;
        try{
            long age=System.currentTimeMillis()-Files.getLastModifiedTime(req).toMillis();
            String id=new String(Files.readAllBytes(req), StandardCharsets.US_ASCII);
            Files.delete(req);
            if(age<0||age>10000||!id.matches("[0-9a-f]{32}"))return;
            String result;
            try{
                Class<?> mc=Class.forName("net.minecraft.client.Minecraft");
                Object client=mc.getMethod("func_71410_x").invoke(null);
                result=open(mc.getMethod("func_71401_C").invoke(client));
            }catch(Exception ex){result="ERROR";ex.printStackTrace();}
            Path tmp=dir.resolve(id+".tmp");
            Files.write(tmp,result.getBytes(StandardCharsets.US_ASCII),StandardOpenOption.CREATE_NEW);
            Files.move(tmp,dir.resolve(id),StandardCopyOption.ATOMIC_MOVE);
        }catch(Exception ex){ex.printStackTrace();}
    }
    String open(Object server)throws Exception{
        if(server==null)return "NO_WORLD";
        Class<?> type=server.getClass();
        if(!(Boolean)type.getMethod("func_71278_l").invoke(server))return "NO_WORLD";
        if(opened==server)return String.valueOf(port);
        if((Boolean)type.getMethod("func_71344_c").invoke(server))return "ALREADY_PUBLIC";
        Field published=Class.forName("net.minecraft.server.integrated.IntegratedServer").getDeclaredField("field_71346_p");
        published.setAccessible(true);
        InetAddress local=InetAddress.getByName("127.0.0.1");
        int selected;
        try(ServerSocket reserve=new ServerSocket(0,1,local)){selected=reserve.getLocalPort();}
        Object network=type.getMethod("func_147137_ag").invoke(server);
        network.getClass().getMethod("func_151265_a",InetAddress.class,int.class).invoke(network,local,selected);
        published.setBoolean(server,true);
        type.getMethod("func_71229_d",boolean.class).invoke(server,false);
        opened=server;
        port=selected;
        return String.valueOf(port);
    }
}
