alter table public.letters add column attachment text check(octet_length(attachment)<=524288);
alter table public.letters add column kind text check(kind in ('pack','join'));
alter table public.letters add constraint valid_attachment check ((attachment is null)=(kind is null));
grant insert(attachment,kind) on public.letters to authenticated;
create function public.friend_view(chat uuid) returns jsonb language sql stable security invoker set search_path='' as $$
 select jsonb_build_object(
 'links',coalesce((select jsonb_agg(b) from public.bonds b),'[]'),
 'names',coalesce((select jsonb_agg(p) from public.players p),'[]'),
 'online',coalesce((select jsonb_agg(s) from public.pulses s where seen>now()-interval '40 seconds'),'[]'),
 'latest',(select id from public.letters where bond=chat order by sent desc,id desc limit 1))
$$;
create function public.friend_ping(label text) returns void language sql security invoker set search_path='' as $$
 insert into public.pulses(activity) values(label) on conflict(player) do update set activity=excluded.activity
$$;
revoke all on function public.friend_view(uuid),public.friend_ping(text) from public,anon;
grant execute on function public.friend_view(uuid),public.friend_ping(text) to authenticated;