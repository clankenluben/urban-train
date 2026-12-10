namespace Example.Core.Infrastructure
{
  using Autofac;
  using Castle.DynamicProxy;
  using Example.Core.Factories;
  using Example.Core.Interfaces;
  using Example.Core.Interceptors;
  using Example.Core.Models;
  using Example.Core.Services;
  using Microsoft.Extensions.Configuration;
  using Microsoft.Extensions.Logging;
  using Microsoft.Extensions.Logging.Abstractions;

  public class AutofacInstaller : Module
  {
    protected override void Load(ContainerBuilder builder)
    {
      builder.Register(context => DatabaseRoutingOptions.FromConfiguration(context.Resolve<IConfiguration>()))
        .AsSelf()
        .SingleInstance();

      builder.RegisterType<DatabaseConnectionFactory>()
        .As<IDatabaseConnectionFactory>()
        .SingleInstance();

      builder.RegisterType<PostgresRoutineCatalog>()
        .As<IPostgresRoutineCatalog>()
        .SingleInstance();

      builder.RegisterType<PerformanceTelemetrySink>()
        .As<IPerformanceTelemetrySink>()
        .SingleInstance();

      builder.Register(context => NullLoggerFactory.Instance)
        .As<ILoggerFactory>()
        .SingleInstance()
        .IfNotRegistered(typeof(ILoggerFactory));

      builder.RegisterGeneric(typeof(Logger<>))
        .As(typeof(ILogger<>))
        .SingleInstance()
        .IfNotRegistered(typeof(ILogger<>));

      builder.RegisterType<UnitOfWorkFactory>()
        .As<IUnitOfWorkFactory>()
        .SingleInstance();

      builder.RegisterType<UnitOfWorkInterceptor>()
        .AsSelf()
        .SingleInstance();

      builder.RegisterType<DatabaseRoutingStartupValidator>()
        .As<IStartable>()
        .SingleInstance();

      builder.Register(c => new ProxyGenerator()).SingleInstance();
    }
  }
}
