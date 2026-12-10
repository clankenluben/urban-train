create or replace function "Example"."CreateExampleItem"(
  p_name varchar(256),
  p_description text default null
)
returns table("Data" text, "TotalEntities" integer, "ResultCode" text)
language plpgsql
as $$
declare
  v_id integer;
begin
  insert into "Example"."ExampleItem"
  (
    "Name",
    "Description"
  )
  values
  (
    p_name,
    p_description
  )
  returning "Id" into v_id;

  return query
  select
    (
      select row_to_json(e)::text
      from "Example"."ExampleItem" e
      where e."Id" = v_id
      limit 1
    ) as "Data",
    1 as "TotalEntities",
    'Success'::text as "ResultCode";
end;
$$;
