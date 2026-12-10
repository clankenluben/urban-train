# Example.Repository

This project is the data access boundary.

- Add one interface in `Interfaces` and one implementation in `Repositories` per feature area.
- Register repositories in `Infrastructure/RepositoryInstaller.cs`.
- Repository methods should be small pass-throughs to `UnitOfWorkContext.Current` using constants from `Example.DataModel.StoredProcedures`.
- Return `StoredProcResponse<T>` from repository methods so implementation services can map result codes, totals, and data consistently.
- Do not inject database connections directly into repositories; the unit of work owns connection and transaction lifetime.
