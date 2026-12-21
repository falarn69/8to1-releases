create table public.players (
 id uuid primary key default auth.uid() references auth.users(id) on delete cascade,
 nick text not null check(length(btrim(nick)) between 1 and 16 and nick !~ '[[:cntrl:]]')
);
create table public.bonds (
 id uuid primary key default gen_random_uuid(),
 sender uuid not null default auth.uid() references public.players on delete cascade,
 recipient uuid not null references public.players on delete cascade,
 accepted boolean not null default false,
 blocked_by uuid check(blocked_by in(sender,recipient)),
 check(sender<>recipient)
);
create unique index bond_pair on public.bonds(least(sender,recipient),greatest(sender,recipient));
create index bond_sender on public.bonds(sender);
create index bond_recipient on public.bonds(recipient);
create table public.pulses(
 player uuid primary key default auth.uid() references public.players on delete cascade,
 seen timestamptz not null default now(),
 activity text not null default '' check(length(activity)<=80 and activity !~ '[[:cntrl:]]')
);
create table public.letters (
 id uuid primary key default gen_random_uuid(),
 bond uuid not null references public.bonds on delete cascade,
 author uuid not null default auth.uid() references public.players on delete cascade,
 sent timestamptz not null default clock_timestamp(),
 body text not null check(length(btrim(body)) between 1 and 500 and body !~ '[[:cntrl:]]'),
 project text check(project ~ '^[A-Za-z0-9]{8}$')
);
create index recent_messages on public.letters(bond,sent desc);
create index message_author on public.letters(author);
alter table public.players enable row level security;
alter table public.bonds enable row level security;
alter table public.pulses enable row level security;
alter table public.letters enable row level security;
revoke all on public.players,public.bonds,public.pulses,public.letters from public,anon,authenticated;
grant select on public.players,public.bonds,public.pulses,public.letters to authenticated;
grant insert(nick),update(nick) on public.players to authenticated;
grant insert(recipient),update(accepted,blocked_by),delete on public.bonds to authenticated;
grant insert(activity),update(activity),delete on public.pulses to authenticated;
grant insert(bond,body,project) on public.letters to authenticated;

create policy linked on public.bonds for select to authenticated using
 ((select auth.uid()) in(sender,recipient) and (blocked_by is null or blocked_by=(select auth.uid())));
create policy invite on public.bonds for insert to authenticated with check
 (sender=(select auth.uid()) and not accepted and blocked_by is null);
create policy respond on public.bonds for update to authenticated using
 ((select auth.uid()) in(sender,recipient) and blocked_by is null)
 with check (blocked_by=(select auth.uid()) or (blocked_by is null and recipient=(select auth.uid()) and accepted));
create policy forget on public.bonds for delete to authenticated using
 ((select auth.uid()) in(sender,recipient) and (blocked_by is null or blocked_by=(select auth.uid())));
create policy known on public.players for select to authenticated using
 (id=(select auth.uid()) or exists(select from public.bonds b where players.id in(b.sender,b.recipient) and (select auth.uid()) in(b.sender,b.recipient)));
create policy register on public.players for insert to authenticated with check(id=(select auth.uid()));
create policy rename_self on public.players for update to authenticated using(id=(select auth.uid())) with check(id=(select auth.uid()));
create policy status_read on public.pulses for select to authenticated using
 (player=(select auth.uid()) or exists(select from public.bonds b where b.accepted and b.blocked_by is null and pulses.player in(b.sender,b.recipient) and (select auth.uid()) in(b.sender,b.recipient)));
create policy status_create on public.pulses for insert to authenticated with check(player=(select auth.uid()));
create policy status_write on public.pulses for update to authenticated using(player=(select auth.uid())) with check(player=(select auth.uid()));
create policy status_clear on public.pulses for delete to authenticated using(player=(select auth.uid()));
create policy read_chat on public.letters for select to authenticated using
 (exists(select from public.bonds b where b.id=bond and b.accepted and b.blocked_by is null and (select auth.uid()) in(b.sender,b.recipient)));
create policy send_chat on public.letters for insert to authenticated with check
 (author=(select auth.uid()) and exists(select from public.bonds b where b.id=bond and b.accepted and b.blocked_by is null and (select auth.uid()) in(b.sender,b.recipient)));

create schema if not exists social_internal;
revoke all on schema social_internal from public,anon,authenticated;
create function social_internal.limit_social() returns trigger language plpgsql security invoker set search_path='' as $$
begin
 if auth.uid() is null then raise exception 'login required'; end if;
 if tg_table_name='pulses' then new.seen=clock_timestamp(); return new; end if;
 perform pg_advisory_xact_lock(hashtext(auth.uid()::text));
 if tg_table_name='bonds' then
   if (select count(*) from public.bonds where sender=auth.uid() and not accepted)>=25 then raise exception 'invite limit'; end if;
 elsif (select count(*) from public.letters where author=auth.uid() and sent>now()-interval '1 minute')>=30 then raise exception 'message limit';
 end if;
 return new;
end $$;
revoke execute on function social_internal.limit_social() from public,anon,authenticated;
create trigger stamp before update on public.pulses for each row execute function social_internal.limit_social();
create trigger limit_invites before insert on public.bonds for each row execute function social_internal.limit_social();
create trigger limit_chat before insert on public.letters for each row execute function social_internal.limit_social();
