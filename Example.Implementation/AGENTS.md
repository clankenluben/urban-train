# Example.Implementation

This project contains business/application services and mapping profiles.

- Add service interfaces under `Interfaces` and implementations under `Services`.
- Register service interfaces in `Infrastructure/ServiceInstaller.cs` with interface interceptors and `UnitOfWorkInterceptor`.
- Put `[UnitOfWork]` on service methods that call repositories.
- Use AutoMapper profiles under `Profiles` to map contract requests to data model requests and `StoredProcResponse<T>` to contract responses.
- Keep HTTP-specific concerns out of services. Controllers decide routes/status behavior; services coordinate validation, mapping, and repository calls.
