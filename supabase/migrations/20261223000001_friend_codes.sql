alter table public.players add column friend_code text not null default upper(left(gen_random_uuid()::text,8)||left(gen_random_uuid()::text,2)) unique;
create function social_internal.code_target(code text) returns uuid language sql stable security definer set search_path='' as $$
 select id from public.players where friend_code=code and id<>auth.uid() and auth.uid() is not null
$$;
revoke all on function social_internal.code_target(text) from public,anon;
grant usage on schema social_internal to authenticated;
grant execute on function social_internal.code_target(text) to authenticated;
create function public.invite_code(code text) returns void language plpgsql security invoker set search_path='' as $$
declare target uuid;
begin
 target:=social_internal.code_target(upper(replace(trim(code),'-','')));
 if target is null then raise exception 'invalid friend code'; end if;
 insert into public.bonds(recipient) values(target);
end $$;
revoke all on function public.invite_code(text) from public,anon;
grant execute on function public.invite_code(text) to authenticated;