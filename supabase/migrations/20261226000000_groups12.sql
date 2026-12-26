create schema friends12;
revoke all on schema friends12 from public, anon, authenticated;
create table friends12.rooms(
 id uuid primary key default gen_random_uuid(), creator uuid not null references public.players on delete cascade,
 title text not null check(length(title) between 1 and 24 and title !~ '[[:cntrl:]]'), icon text not null check(icon in ('grass','chest','crystal')),
 pin uuid, epoch int not null default 1, created timestamptz not null default now());
create index rooms_owner on friends12.rooms(creator);
create table friends12.members(
 room uuid references friends12.rooms on delete cascade, player uuid references public.players on delete cascade,
 role text not null check(role in ('owner','admin','member','invite')), ready int default 0,
 seen timestamptz, typing timestamptz, primary key(room,player));
create index members_player on friends12.members(player);
create table friends12.posts(
 id uuid primary key default gen_random_uuid(),room uuid not null references friends12.rooms on delete cascade,
 author uuid not null references public.players on delete cascade, body text not null check(length(body) between 1 and 500),
 sent timestamptz default clock_timestamp(), reply uuid, pack text check(octet_length(pack)<=524288));
create index posts_feed on friends12.posts(room,sent desc);
create index posts_sender on friends12.posts(author,sent);
create table friends12.likes(post uuid references friends12.posts on delete cascade,player uuid references public.players on delete cascade,primary key(post,player));
create index likes_player on friends12.likes(player);
alter table friends12.rooms enable row level security;
alter table friends12.members enable row level security;
alter table friends12.posts enable row level security;
alter table friends12.likes enable row level security;
create function friends12.run(op text,r uuid,t uuid,v text,extra text) returns jsonb language plpgsql security definer set search_path='' as $$
declare u uuid:=auth.uid(); myrole text; otherrole text; result jsonb; rev int;
begin
 if u is null or not exists(select from public.players where id=u) then raise exception 'account';end if;
 if op='index' then
 return coalesce((select jsonb_agg(jsonb_build_object('id',g.id,'title',g.title,'icon',g.icon,'role',m.role,'unread',
 exists(select from friends12.posts p where p.room=g.id and p.sent>coalesce(m.seen,'epoch') and p.author<>u)) order by g.created desc)
 from friends12.rooms g join friends12.members m on g.id=m.room where m.player=u),'[]');
 end if;
 if op='create' then
 perform pg_advisory_xact_lock(hashtext(u::text));
 if (select count(*) from friends12.rooms where creator=u)>=12 then raise exception 'limit';end if;
 insert into friends12.rooms(creator,title,icon) values(u,btrim(v),extra) returning id into r;
 insert into friends12.members(room,player,role) values(r,u,'owner');
 return to_jsonb(r);
 end if;
 if op not in ('view','read','typing','download') then perform 1 from friends12.rooms where id=r for update;end if;
 select role into myrole from friends12.members where room=r and player=u;
 if myrole is null then raise exception 'denied';end if;
 if op='leave' and myrole<>'owner' then delete from friends12.members where room=r and player=u;return 'true';end if;
 if myrole='invite' then
 if op<>'accept' then raise exception 'invited';end if;
 update friends12.members set role='member' where room=r and player=u;return 'true';
 end if;
 select epoch into rev from friends12.rooms where id=r;
 if op='view' then
 select jsonb_build_object('role',myrole,'epoch',rev,'pin',g.pin,
 'members',(select jsonb_agg(jsonb_build_object('id',m.player,'name',coalesce(p.login,p.nick),'role',m.role,'ready',m.ready=rev,'typing',coalesce(m.typing>now()-interval '5 seconds',false),'seen',m.seen) order by m.player)
 from friends12.members m join public.players p on m.player=p.id where m.room=r),
 'posts',coalesce((select jsonb_agg(x order by x.sent) from
 (select a.id,a.author,a.body,a.sent,a.pack is not null as shared,
 (select left(b.body,48) from friends12.posts b where b.id=a.reply and b.room=r) as quote,
 (select count(*) from friends12.likes l where l.post=a.id) as likes
 from friends12.posts a where a.room=r order by (a.id is not distinct from g.pin) desc,a.sent desc limit 50)x),'[]'))
 into result from friends12.rooms g where g.id=r;
 return result;
 elsif op='typing' then update friends12.members set typing=now() where room=r and player=u;
 elsif op='read' then update friends12.members set seen=greatest(seen,(select sent from friends12.posts where id=t and room=r)) where room=r and player=u;
 elsif op='ready' then update friends12.members set ready=case when v='yes' then rev else 0 end where room=r and player=u;
 elsif op='download' then return (select to_jsonb(pack) from friends12.posts where id=t and room=r);
 elsif op='like' and exists(select from friends12.posts where id=t and room=r) then
 delete from friends12.likes where post=t and player=u;
 if not found then insert into friends12.likes values(t,u);end if;
 elsif op='send' then
 perform pg_advisory_xact_lock(hashtext(u::text));
 if (select count(*) from friends12.posts where author=u and sent>now()-interval '1 minute')>=40 or
 (extra is not null and (select count(*) from friends12.posts where author=u and pack is not null and sent>now()-interval '1 day')>=10) then raise exception 'limit';end if;
 if t is not null and not exists(select from friends12.posts where room=r and id=t) then raise exception 'reply';end if;
 insert into friends12.posts(room,author,body,reply,pack) values(r,u,btrim(v),t,extra);
 update friends12.members set typing=null where room=r and player=u;
 elsif myrole in ('owner','admin') then
 select role into otherrole from friends12.members where room=r and player=t;
 if op='invite' and otherrole is null and (select count(*) from friends12.members where room=r)<16
 and exists(select from public.bonds where accepted and blocked_by is null and ((sender=u and recipient=t) or (sender=t and recipient=u)))
 and not exists(select from public.bonds b join friends12.members m on m.room=r where b.blocked_by is not null and ((b.sender=t and b.recipient=m.player) or (b.recipient=t and b.sender=m.player))) then
 insert into friends12.members(room,player,role) values(r,t,'invite');
 elsif op='pin' and exists(select from friends12.posts where id=t and room=r) then update friends12.rooms set pin=case when pin=t then null else t end where id=r;
 elsif op='reset' then update friends12.rooms set epoch=epoch+1 where id=r;
 elsif op='kick' and (otherrole in ('member','invite') or (otherrole='admin' and myrole='owner')) then delete from friends12.members where room=r and player=t;
 elsif op='admin' and myrole='owner' and otherrole in ('member','admin') then update friends12.members set role=case when role='member' then 'admin' else 'member' end where player=t and room=r;
 elsif op='rename' and myrole='owner' then update friends12.rooms set title=btrim(v),icon=extra where id=r;
 elsif op='delete' and myrole='owner' then delete from friends12.rooms where id=r;
 else raise exception 'denied';end if;
 else raise exception 'denied';end if;
 return 'true';
end $$;
revoke all on function friends12.run(text,uuid,uuid,text,text) from public,anon;
grant usage on schema friends12 to authenticated;
grant execute on function friends12.run(text,uuid,uuid,text,text) to authenticated;
create function public.groups12(op text,r uuid default null,t uuid default null,v text default null,extra text default null)
returns jsonb language sql security invoker set search_path='' as $$select friends12.run(op,r,t,v,extra)$$;
revoke all on function public.groups12(text,uuid,uuid,text,text) from public,anon;
grant execute on function public.groups12(text,uuid,uuid,text,text) to authenticated;
