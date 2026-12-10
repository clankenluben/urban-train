# Example.API

This project is the ASP.NET Core host. Keep HTTP concerns here: routing, controller actions, swagger setup, CORS, middleware, and composition root wiring.

- Register Autofac modules in `Program.cs`: `Example.Core.Infrastructure.AutofacInstaller`, `Example.Implementation.Infrastructure.ServiceInstaller`, and `Example.Repository.Infrastructure.RepositoryInstaller`.
- Controllers should be thin. Inject an implementation-layer service interface, bind route/body values, and return contract response types.
- Keep auth out unless the target product needs it. The Backend project uses auth-specific filters and token utilities, but this template intentionally starts without them.
- Add a Swagger document per feature group with `ApiExplorerSettings(GroupName = "...")` when a controller grows into its own API area.
- Do not call repositories or `UnitOfWorkContext` from controllers.
