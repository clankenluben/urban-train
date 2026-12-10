# Example.Contracts

This project defines the API boundary shared by callers and controllers.

- Put incoming HTTP body models under `Request`.
- Put API response envelopes under `Response` and inherit from `ResponseBase` when returning stored procedure results.
- Put wire DTOs under `Dtos`; these should be stable, caller-facing shapes rather than database rows.
- Do not reference `Example.DataModel`, repositories, services, or ASP.NET Core here.
- Keep contracts boring and serializable: public get/set properties, no behavior, no database concerns.
