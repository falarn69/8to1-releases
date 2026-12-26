create function friends12.library(r uuid) returns jsonb language sql stable security definer set search_path='' as $$
select coalesce(jsonb_agg(x order by x.sent desc),'[]') from (
select id,body,sent from friends12.posts p where p.room=r and pack is not null
and exists (select from friends12.members m where m.room=r and m.player=auth.uid() and role<>'invite') order by sent desc limit 100)x
$$;
revoke all on function friends12.library(uuid) from public,anon;
grant execute on function friends12.library(uuid) to authenticated;
create function public.group_library12(r uuid) returns jsonb language sql stable security invoker set search_path='' as $$select friends12.library(r)$$;
revoke all on function public.group_library12(uuid) from public,anon;
grant execute on function public.group_library12(uuid) to authenticated;
