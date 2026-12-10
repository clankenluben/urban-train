using Autofac;
using Autofac.Extras.DynamicProxy;
using Example.Core.Interceptors;
using Example.Implementation.Interfaces;
using Example.Implementation.Services;

namespace Example.Implementation.Infrastructure
{
  public class ServiceInstaller : Module
  {
    protected override void Load(ContainerBuilder builder)
    {
      builder.RegisterType<ExampleItemService>()
        .As<IExampleItemService>()
        .EnableInterfaceInterceptors()
        .InterceptedBy(typeof(UnitOfWorkInterceptor))
        .InstancePerLifetimeScope();
    }
  }
}
