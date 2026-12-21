// Only upgrade the caller's own anonymous Supabase identity. No credentials in logs.
const base = Deno.env.get("SUPABASE_URL") + "/auth/v1";
const key = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;
const reply = (status:number) => Response.json({ok:status===200},{status,headers:{"Cache-Control":"no-store"}});
Deno.serve(async req => {
  if(req.method!=="POST") return reply(405);
  const authorization=req.headers.get("authorization");
  if(!authorization?.startsWith("Bearer ")) return reply(401);
  try {
    const {login,password}=await req.json();
    if(typeof login!=="string"||!/^[a-z0-9_]{3,16}$/.test(login)||
       typeof password!=="string"||password.trim().length<8||new TextEncoder().encode(password).length>72)return reply(400);
    const check=await fetch(base+"/user",{headers:{apikey:key,authorization}});
    if(!check.ok)return reply(401);
    const user=await check.json();
    if(!user.id||user.is_anonymous!==true||user.email||user.app_metadata?.friends_login)return reply(403);
    const res=await fetch(base+"/admin/users/"+encodeURIComponent(user.id),{
      method:"PUT",headers:{apikey:key,Authorization:"Bearer "+key,"Content-Type":"application/json"},
      body:JSON.stringify({email:login+"@login.8to1.invalid",email_confirm:true,password,
        app_metadata:{friends_login:login}})
    });
    if(!res.ok){
      const err=await res.json();
      return reply(err.code==="email_exists"||err.code==="user_already_exists"||res.status===409?409:res.status===422?422:502);
    }
    await res.body?.cancel();
    return reply(200);
  }catch{return reply(500);}
});