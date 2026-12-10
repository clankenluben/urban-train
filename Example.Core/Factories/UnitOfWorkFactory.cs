using Example.Core.Components;
using Example.Core.Interfaces;
using Example.Core.Models;
using Microsoft.Extensions.Logging;
using System.Data;

namespace Example.Core.Factories
{
  public class UnitOfWorkFactory : IUnitOfWorkFactory
  {
    private readonly IDatabaseConnectionFactory _databaseConnectionFactory;
    private readonly IStoredProcedureMetadataProvider _storedProcedureMetadataProvider;
    private readonly IPostgresRoutineCatalog _postgresRoutineCatalog;
    private readonly IPerformanceTelemetrySink _performanceTelemetrySink;
    private readonly DatabaseRoutingOptions _routingOptions;
    private readonly ILoggerFactory _loggerFactory;

    public UnitOfWorkFactory(
      IDatabaseConnectionFactory databaseConnectionFactory,
      IStoredProcedureMetadataProvider storedProcedureMetadataProvider,
      IPostgresRoutineCatalog postgresRoutineCatalog,
      IPerformanceTelemetrySink performanceTelemetrySink,
      DatabaseRoutingOptions routingOptions,
      ILoggerFactory loggerFactory)
    {
      _databaseConnectionFactory = databaseConnectionFactory ?? throw new ArgumentNullException(nameof(databaseConnectionFactory));
      _storedProcedureMetadataProvider = storedProcedureMetadataProvider ?? throw new ArgumentNullException(nameof(storedProcedureMetadataProvider));
      _postgresRoutineCatalog = postgresRoutineCatalog ?? throw new ArgumentNullException(nameof(postgresRoutineCatalog));
      _performanceTelemetrySink = performanceTelemetrySink ?? throw new ArgumentNullException(nameof(performanceTelemetrySink));
      _routingOptions = routingOptions ?? throw new ArgumentNullException(nameof(routingOptions));
      _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    }

    public IUnitOfWork Create()
    {
      IDbConnection? sqlServerConnection = _routingOptions.RequiresSqlServerConnection
        ? _databaseConnectionFactory.CreateSqlServerConnection()
        : null;

      IDbConnection? postgresConnection = _routingOptions.RequiresPostgresConnection
        ? _databaseConnectionFactory.CreatePostgresConnection()
        : null;

      return new UnitOfWork(
        sqlServerConnection,
        postgresConnection,
        _storedProcedureMetadataProvider,
        _postgresRoutineCatalog,
        _performanceTelemetrySink,
        _routingOptions,
        _loggerFactory.CreateLogger<UnitOfWork>());
    }
  }
}
