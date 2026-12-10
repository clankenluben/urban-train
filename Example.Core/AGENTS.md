# Example.Core

This project contains cross-cutting backend infrastructure copied from the Backend approach: unit of work, database routing, stored procedure execution, telemetry hooks, and Autofac registrations.

- Service methods opt into transactions with `[UnitOfWork]`; the Autofac interceptor opens the unit of work before repository calls.
- Repositories use `UnitOfWorkContext.Current.Query<T>()` or `QueryForUser<T>()`. This Example template favors `Query<T>()` because auth is intentionally omitted.
- Stored procedure metadata is supplied by the repository project and is required at startup.
- The database routing defaults in `Example.API/appsettings.json` are SQL Server only with dual-write disabled. Switch `ReadSource`, `WritePrimary`, and connection strings when enabling Postgres.
- If Postgres is enabled, keep SQL functions in schema `Example` and name parameters with the `p_` prefix so the routine catalog can match request properties.
