using Autofac;
using Example.Core.Interfaces;
using Example.Repository.Interfaces;
using Example.Repository.Repositories;

namespace Example.Repository.Infrastructure
{
  public class RepositoryInstaller : Module
  {
    protected override void Load(ContainerBuilder builder)
    {
      builder.RegisterType<StoredProcedureMetadataProvider>()
        .As<IStoredProcedureMetadataProvider>()
        .SingleInstance();

      builder.RegisterType<ExampleItemRepository>()
        .As<IExampleItemRepository>();
    }
  }
}
