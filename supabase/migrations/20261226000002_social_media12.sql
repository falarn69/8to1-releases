alter table public.letters drop constraint letters_kind_check, add constraint letters_kind_check check(kind in ('pack','join','photo','gift'));
create function friends12.media_limit() returns trigger language plpgsql security invoker set search_path='' as $$
begin
 if new.kind in ('photo','gift') then
 if new.kind='gift' and new.attachment !~ '^[0-6]$' then raise exception 'invalid';end if;
 if new.kind='photo' and length(new.attachment)>180000 then raise exception 'size';end if;
 perform pg_advisory_xact_lock(hashtext(new.author::text));
 if (select count(*) from public.letters where author=new.author and kind=new.kind and sent>now()-interval '1 day')>=15 then raise exception 'limit';end if;
 end if;
 return new;
end $$;
revoke all on function friends12.media_limit() from public,anon,authenticated;
create trigger media_limit before insert on public.letters for each row execute function friends12.media_limit();
