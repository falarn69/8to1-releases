using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace LauncherLab;

internal sealed class Social : IDisposable
{
    internal record Config(string Reference,string Key);
    internal record Session(Guid User,string Access,string Refresh,long Until,string? Login=null);
    internal record Player(Guid id,string nick,string? login,string friend_code);
    internal record Bond(Guid id,Guid sender,Guid recipient,bool accepted,Guid? blocked_by);
    internal record Pulse(Guid player,DateTimeOffset seen,string activity);
    internal record Letter(Guid author,string body,DateTimeOffset sent,string? project);
    readonly HttpClient client=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(15)};
    readonly SemaphoreSlim gate=new(1,1);
    readonly string file;
    Session? session;
    public Guid Me=>session?.User??Guid.Empty;
    public string? Login=>session?.Login;
    public bool Registered=>Login!=null;
    public bool Legacy=>session!=null&&!Registered;
    readonly string legacy;
    public Social(Config cfg,string dir)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(cfg.Reference,@"\A[a-z0-9]{20}\z")||!cfg.Key.StartsWith("sb_publishable_"))throw new InvalidDataException("Проверь открытый ключ и адрес проекта.");
        client.BaseAddress=new Uri($"https://{cfg.Reference}.supabase.co/");
        client.DefaultRequestHeaders.Add("apikey",cfg.Key);
        legacy=Path.Combine(dir,"friends-"+cfg.Reference+".bin");
        file=Path.Combine(dir,"account-"+cfg.Reference+".bin");
        Restore();
    }
    void Restore(){
        var source=File.Exists(file)?file:legacy;
        session=null;
        if(File.Exists(source))session=JsonSerializer.Deserialize<Session>(ProtectedData.Unprotect(File.ReadAllBytes(source),null,DataProtectionScope.CurrentUser))??throw new InvalidDataException();
    }
    async Task<JsonElement> Request(string url,HttpMethod method,object? body,string? access)
    {
        using var req=new HttpRequestMessage(method,url);
        if(body!=null)req.Content=JsonContent.Create(body);
        if(access!=null)req.Headers.Authorization=new("Bearer",access);
        using var result=await client.SendAsync(req);
        if(!result.IsSuccessStatusCode)
        {
            var message=await result.Content.ReadAsStringAsync();
            throw new IOException((int)result.StatusCode switch{
                _ when message.Contains("invalid friend code")=>"Проверь код друга.",
                409 when url.StartsWith("functions/")=>"Логин занят. Войди или выбери другой.",
                422 when url.StartsWith("functions/")=>"Логин занят или пароль слишком простой.",
                400 when url.Contains("grant_type=password")=>"Неверный логин или пароль.",
                403 when url.StartsWith("functions/")=>"Профиль уже зарегистрирован. Нажми «Войти».",
                409 when message.Contains("23503")=>"Проверь код друга.",
                409=>"Заявка уже существует или недоступна.",
                429=>"Слишком много попыток. Попробуй позже.",
                401=>"Сессия истекла. Проверь подключение.",
                _ when message.Contains("anonymous_provider_disabled")=>"В проекте выключен вход без почты.",
                _ when message.Contains("message limit")=>"Подожди минуту перед отправкой.",
                _ when message.Contains("invite limit")=>"Нельзя отправить больше 25 заявок одновременно.",
                _=>"Сервис друзей недоступен. Код "+(int)result.StatusCode});
        }
        var text=await result.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(text)?default:JsonSerializer.Deserialize<JsonElement>(text);
    }
    async Task Authenticate(bool create)
    {
        if(session==null&&!create)throw new IOException("Сначала подключи профиль.");
        if(session!=null && session.Until>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+90)return;
        var data=session==null?await Request("auth/v1/signup",HttpMethod.Post,new{data=new{}},null):
            await Request("auth/v1/token?grant_type=refresh_token",HttpMethod.Post,new{refresh_token=session.Refresh},null);
        StoreSession(data);
    }
    void StoreSession(JsonElement data){
        string? login=null;
        if(data.GetProperty("user").TryGetProperty("app_metadata",out var meta)&&meta.TryGetProperty("friends_login",out var value))login=value.GetString();
        var next=new Session(data.GetProperty("user").GetProperty("id").GetGuid(),data.GetProperty("access_token").GetString()!,
            data.GetProperty("refresh_token").GetString()!,DateTimeOffset.UtcNow.ToUnixTimeSeconds()+data.GetProperty("expires_in").GetInt64(),login);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string target=login==null?legacy:file;
        string tmp=target+Guid.NewGuid().ToString("N");
        File.WriteAllBytes(tmp,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(next),null,DataProtectionScope.CurrentUser));
        File.Move(tmp,target,true);session=next;
    }
    public async Task SignIn(string login,string password,bool register)
    {
        login=login.Trim().ToLowerInvariant();
        if(!System.Text.RegularExpressions.Regex.IsMatch(login,@"\A[a-z0-9_]{3,16}\z"))
            throw new IOException("Логин — 3–16 латинских букв, цифр или _.");
        if(password.Trim().Length<8||System.Text.Encoding.UTF8.GetByteCount(password)>72)
            throw new IOException("Пароль от 8 символов, максимум 72 байта.");
        await gate.WaitAsync();
        try{
            if(register){
                await Authenticate(true);
                if(Registered)throw new IOException("Профиль уже зарегистрирован. Войди.");
                await Request("functions/v1/friends-register",HttpMethod.Post,new{login,password},session!.Access);
            }
            var data=await Request("auth/v1/token?grant_type=password",HttpMethod.Post,new{email=login+"@login.8to1.invalid",password},null);
            if(!data.GetProperty("user").GetProperty("app_metadata").TryGetProperty("friends_login",out var id)||id.GetString()!=login)
                throw new IOException("Это не аккаунт друзей 8to1.");
            var prior=Me;
            StoreSession(data);pulseKnown=false;
            if(prior==Me&&File.Exists(legacy))File.Delete(legacy);
        }finally{gate.Release();}
        await Sync();
    }
    public async Task Sync(){
        var match="players?id=eq."+Me;
        var rows=await Read<Player>(match);
        if(rows.Length==0)await Change("players",new{nick=Login});
        else if(rows[0].login!=Login)await Change(match,new{nick=Login},HttpMethod.Patch);
    }
    public async Task SignOut(){
        await gate.WaitAsync();
        try{
            if(Registered){
                var old=session!;
                File.Delete(file);session=null;pulseKnown=false;
                try{
                    await Request("rest/v1/pulses?player=eq."+old.User,HttpMethod.Delete,null,old.Access);
                    await Request("auth/v1/logout?scope=local",HttpMethod.Post,null,old.Access);
                }catch(HttpRequestException){}catch(TaskCanceledException){}catch(IOException){}
                Restore();
            }
        }finally{gate.Release();}
    }
#if INSPECT
    internal async Task Guest(){await Authenticate(true);await Change("players",new{nick="Tester"});}
#endif
    public async Task<JsonElement> Change(string path,object? body=null,HttpMethod? method=null)
    {
        await gate.WaitAsync();
        try{await Authenticate(false);return await Request("rest/v1/"+path,method??HttpMethod.Post,body,session!.Access);}
        finally{gate.Release();}
    }
    public async Task<T[]> Read<T>(string path)=>(await Change(path,null,HttpMethod.Get)).Deserialize<T[]>()??[];
    public async Task Ping(string activity)
    {
        var path="pulses?player=eq."+Me;
        await Change(path,new{activity},HttpMethod.Patch);
        if(!pulseKnown)
        {
            if((await Read<Pulse>(path)).Length==0)await Change("pulses",new{activity});
            pulseKnown=true;
        }
    }
    internal static readonly Config Production=new("zqhqdnzqskjmdgienzyr","sb_publishable_FZCxXTYaIYmjYMB8DQGf9A_nGewv6jT");
    public async Task Hide(){pulseKnown=false;await Change("pulses?player=eq."+Me,null,HttpMethod.Delete);}
    bool pulseKnown;
    public void Dispose()=>client.Dispose();
}