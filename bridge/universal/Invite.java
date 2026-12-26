package eighttoone.lan;
import java.lang.reflect.*;
import java.util.concurrent.*;
import java.net.ServerSocket;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.atomic.AtomicBoolean;

// No packets, authentication or server settings are modified. Only the game's
// public single-player LAN action is called, on the client thread.
public final class Invite {
    private static final AtomicBoolean started=new AtomicBoolean();
    private static volatile Runnable legacyTask;
    private static java.lang.ref.WeakReference<Object> last=new java.lang.ref.WeakReference<>(null);
    private static int port;
    public static void start(){
        String key=System.getenv("EIGHTTOONE_INVITE"),root=System.getenv("EIGHTTOONE_TMP");
        if(root==null||key==null||!key.matches("[a-f0-9]{32}")||!started.compareAndSet(false,true))return;
        Path dir=Paths.get(root,"8to1-"+key);
        Thread t=new Thread(()->poll(dir),"8to1 world invites");
        t.setDaemon(true);t.start();
    }
    static Class<?> clientClass()throws Exception{
        for(String name:new String[]{"net.minecraft.class_310","net.minecraft.client.Minecraft","net.minecraft.client.MinecraftClient"}){
            try{return Class.forName(name);}catch(ClassNotFoundException ignored){}
        }
        throw new ClassNotFoundException("Minecraft");
    }
    static Object getter(Object obj,Class<?> type,String... names)throws Exception{
        for(String name:names)try{return type.getMethod(name).invoke(obj);}catch(NoSuchMethodException ignored){}
        throw new NoSuchMethodException(names[0]);
    }
    static Object client(Class<?> mc)throws Exception{
        for(Method m:mc.getMethods())if(Modifier.isStatic(m.getModifiers())&&m.getReturnType()==mc&&m.getParameterCount()==0)return m.invoke(null);
        return getter(null,mc,"getInstance","getMinecraft","method_1551","func_71410_x","m_91087_");
    }
    static Object server(Object mc)throws Exception{
        for(Method m:mc.getClass().getMethods()){
            if(m.getParameterCount()!=0||Modifier.isStatic(m.getModifiers()))continue;
            String name=m.getReturnType().getName();
            if(name.endsWith(".IntegratedServer")||name.equals("net.minecraft.class_1132"))return m.invoke(mc);
        }
        return getter(mc,mc.getClass(),"getSingleplayerServer","getIntegratedServer","getServer","method_1576","func_71401_C","m_91092_");
    }
    static void schedule(Object client,Runnable task)throws Exception{
        if(client instanceof Executor){((Executor)client).execute(task);return;}
        for(String name:new String[]{"addScheduledTask","func_152344_a","func_152343_a","execute","method_18859"}){
            for(Class<?> type:new Class<?>[]{Runnable.class,Callable.class})try{
                client.getClass().getMethod(name,type).invoke(client,type==Runnable.class?task:Executors.callable(task));return;
            }catch(NoSuchMethodException ignored){}
        }
        if(legacyTicks){legacyTask=task;return;}
        throw new NoSuchMethodException("Client scheduler");
    }
    private static boolean legacyTicks;
    // Forge 1.6 has the original tick registry instead of a client executor.
    @SuppressWarnings({"unchecked","rawtypes"})
    public static void registerTick(){
        try{
            Class<?> iface=Class.forName("cpw.mods.fml.common.ITickHandler");
            Class<?> side=Class.forName("cpw.mods.fml.relauncher.Side");
            Class<?> tick=Class.forName("cpw.mods.fml.common.TickType");
            Enum<?> client=(Enum<?>)tick.getField("CLIENT").get(null);
            Object handler=Proxy.newProxyInstance(iface.getClassLoader(),new Class<?>[]{iface},(p,m,a)->{
                switch(m.getName()){
                    case "getLabel":case "toString":return "8to1 Invite";
                    case "hashCode":return System.identityHashCode(p);
                    case "equals":return p==a[0];
                    case "ticks":return EnumSet.of((Enum)client);
                    case "tickEnd":Runnable r=legacyTask;if(r!=null){legacyTask=null;r.run();}break;
                }return null;
            });
            Class.forName("cpw.mods.fml.common.registry.TickRegistry").getMethod("registerTickHandler",iface,side).invoke(null,handler,side.getField("CLIENT").get(null));
            legacyTicks=true;
        }catch(ReflectiveOperationException ignored){}
    }
    static String open(Object server)throws Exception{
        if(server==null)return "NO_WORLD";
        if(server==last.get()&&port>0)return String.valueOf(port);
        Class<?> c=server.getClass();
        try{
            if(Boolean.TRUE.equals(getter(server,c,"isPublished","isRemote","isPublic","func_71344_c","m_6992_"))){
                try{return String.valueOf(getter(server,c,"getPort","getServerPort","func_71215_F","m_7010_"));}
                catch(NoSuchMethodException ex){return "ALREADY_PUBLIC";}
            }
        }catch(NoSuchMethodException ignored){}
        for(Method m:c.getMethods()){
            Class<?>[] t=m.getParameterTypes();
            if(Modifier.isStatic(m.getModifiers())||t.length<2||t.length>3||!t[0].isEnum()||t[1]!=boolean.class)continue;
            boolean old=t.length==2&&m.getReturnType()==String.class;
            boolean modern=t.length==3&&t[2]==int.class&&m.getReturnType()==boolean.class;
            if(!old&&!modern)continue;
            String name=m.getName();
            if(!(name.equals("publishServer")||name.equals("openToLan")||name.equals("shareToLAN")||name.equals("method_3763")||name.equals("func_71206_a")||name.equals("func_213211_a")||name.equals("m_7386_")||t[0].getName().matches(".*[.$](GameMode|GameType|MultiplayerScope|class_1934)")))continue;
            Object mode=null;
            for(Object item:t[0].getEnumConstants()){
                String id=((Enum<?>)item).name();
                if(id.equals("LAN")||id.equals("SURVIVAL")){mode=item;break;}
            }
            if(mode==null)try{mode=t[0].getField("field_9215").get(null);}catch(NoSuchFieldException ignored){}
            if(mode==null)continue;
            int selected;
            if(old){
                String result=(String)m.invoke(server,mode,false);
                if(result==null)return "ERROR";
                selected=Integer.parseInt(result);
            }else{
                try(ServerSocket s=new ServerSocket(0)){selected=s.getLocalPort();}
                if(!Boolean.TRUE.equals(m.invoke(server,mode,false,selected)))return "ERROR";
            }
            if(selected<=0||selected>65535)return "ERROR";
            last=new java.lang.ref.WeakReference<>(server);port=selected;return String.valueOf(port);
        }
        return "UNSUPPORTED";
    }
    static void reply(Path dir,String id,String result){
        try{
            Path tmp=dir.resolve(id+".tmp");
            Files.write(tmp,result.getBytes(StandardCharsets.US_ASCII),StandardOpenOption.CREATE_NEW);
            Files.move(tmp,dir.resolve(id),StandardCopyOption.ATOMIC_MOVE);
        }catch(Exception ignored){}
    }
    static void poll(Path dir){
        Path request=dir.resolve("request");
        while(true){
            try{
                Thread.sleep(250);
                if(!Files.isRegularFile(request,LinkOption.NOFOLLOW_LINKS)||Files.isSymbolicLink(dir)||Files.size(request)!=32)continue;
                long age=System.currentTimeMillis()-Files.getLastModifiedTime(request).toMillis();
                String id=new String(Files.readAllBytes(request),StandardCharsets.US_ASCII);
                Files.delete(request);
                if(age<0||age>7000||!id.matches("[a-f0-9]{32}"))continue;
                long deadline=System.nanoTime()+TimeUnit.SECONDS.toNanos(7);
                try{
                    Object mc=client(clientClass());
                    schedule(mc,()->{
                        if(System.nanoTime()>deadline||!Files.isDirectory(dir,LinkOption.NOFOLLOW_LINKS))return;
                        try{reply(dir,id,open(server(mc)));}
                        catch(Exception|LinkageError ex){reply(dir,id,"ERROR");}
                    });
                }catch(Exception|LinkageError ex){reply(dir,id,"UNSUPPORTED");}
            }catch(InterruptedException ex){return;}catch(Exception ignored){}
        }
    }
}
