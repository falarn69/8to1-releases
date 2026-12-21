alter table public.players add column login text unique check (login ~ '^[a-z0-9_]{3,16}$');
create function social_internal.sync_login() returns trigger language plpgsql security invoker set search_path='' as $$
declare verified text := auth.jwt()->'app_metadata'->>'friends_login';
begin
 if tg_op='UPDATE' and old.login is not null then
   new.login:=old.login;
 else
   new.login:=verified;
 end if;
 if new.login is not null then new.nick:=new.login; end if;
 return new;
end $$;
revoke all on function social_internal.sync_login() from public,anon,authenticated;
create trigger sync_login before insert or update on public.players for each row execute function social_internal.sync_login();