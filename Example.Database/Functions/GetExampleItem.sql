create or replace function "Example"."GetExampleItem"(
  p_id integer
)
returns table("Data" text, "TotalEntities" integer, "ResultCode" text)
language plpgsql
as $$
begin
  if not exists
  (
    select 1
    from "Example"."ExampleItem" e
    where e."Id" = p_id
  )
  then
    return query
    select null::text as "Data", 0 as "TotalEntities", 'NotFound'::text as "ResultCode";
    return;
  end if;

  return query
  select
    (
      select row_to_json(e)::text
      from "Example"."ExampleItem" e
      where e."Id" = p_id
      limit 1
    ) as "Data",
    1 as "TotalEntities",
    'Success'::text as "ResultCode";
end;
$$;
