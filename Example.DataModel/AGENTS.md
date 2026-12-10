# Example.DataModel

This project describes database-facing models and stored procedure names.

- `StoredProcedures` is the source of truth for routine names. Use `[Schema].[Routine]` format even when the implementation is a Postgres function; the Core layer parses that into schema and routine metadata.
- Every stored procedure property must have `[StoredProcedureOperation(StoredProcedureOperationType.Read|Write)]`.
- Put database result row shapes under `Entities`.
- Put repository request shapes under `Request`; these should match routine parameters after ignoring case, underscores, and a leading `p_`.
- Do not put API DTOs or service logic here.
