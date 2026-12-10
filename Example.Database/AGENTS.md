# Example.Database

This project holds database scripts in the same folder order used by the Backend SQL deploy tooling.

- Put schema scripts in `Schema`, tables in `Tables`, views in `Views`, and functions in `Functions`.
- Scripts should be idempotent where practical: `create schema if not exists`, `create table if not exists`, and `create or replace function`.
- Postgres functions should return `Data`, `TotalEntities`, and `ResultCode` columns so `UnitOfWork` can deserialize them into `StoredProcResponse<T>`.
- Use quoted `Example` schema identifiers consistently.
- Function parameters should start with `p_` and line up with data model request property names.
