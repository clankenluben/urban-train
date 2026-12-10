using Autofac;
using Example.Core.Interfaces;
using Example.Core.Models;
using Microsoft.Extensions.Logging;

namespace Example.Core.Services
{
  public sealed class DatabaseRoutingStartupValidator : IStartable
  {
    private readonly DatabaseRoutingOptions _routingOptions;
    private readonly IStoredProcedureMetadataProvider _storedProcedureMetadataProvider;
    private readonly IPostgresRoutineCatalog _postgresRoutineCatalog;
    private readonly ILogger<DatabaseRoutingStartupValidator> _logger;

    public DatabaseRoutingStartupValidator(
      DatabaseRoutingOptions routingOptions,
      IStoredProcedureMetadataProvider storedProcedureMetadataProvider,
      IPostgresRoutineCatalog postgresRoutineCatalog,
      ILogger<DatabaseRoutingStartupValidator> logger)
    {
      _routingOptions = routingOptions;
      _storedProcedureMetadataProvider = storedProcedureMetadataProvider;
      _postgresRoutineCatalog = postgresRoutineCatalog;
      _logger = logger;
    }

    public void Start()
    {
      var metadata = _storedProcedureMetadataProvider.GetAll();

      if (metadata.Count == 0)
      {
        throw new InvalidOperationException("No stored procedure metadata was discovered.");
      }

      _logger.LogInformation(
        "Loaded metadata for {StoredProcedureCount} stored procedure operations.",
        metadata.Count);

      if (!_routingOptions.RequiresPostgresConnection)
      {
        return;
      }

      if (!_routingOptions.ValidatePostgresMappingsOnStartup)
      {
        _logger.LogWarning(
          "Postgres mapping startup validation is disabled by configuration.");
        return;
      }

      var missingFunctions = new List<string>();
      var invalidParameterNames = new List<string>();

      foreach (var operation in metadata)
      {
        if (!_postgresRoutineCatalog.TryGetRoutine(operation.SchemaName, operation.RoutineName, out var routine)
            || routine is null)
        {
          missingFunctions.Add(operation.StoredProcedureName);
          continue;
        }

        foreach (var parameter in routine.Parameters)
        {
          if (!parameter.Name.StartsWith("p_", StringComparison.OrdinalIgnoreCase))
          {
            invalidParameterNames.Add($"{routine.SchemaName}.{routine.RoutineName}:{parameter.Name}");
          }
        }
      }

      if (missingFunctions.Count == 0 && invalidParameterNames.Count == 0)
      {
        _logger.LogInformation(
          "Validated Postgres function mappings for {StoredProcedureCount} stored procedure operations.",
          metadata.Count);
        return;
      }

      var messages = new List<string>();

      if (missingFunctions.Count > 0)
      {
        messages.Add($"Missing Postgres functions: {string.Join(", ", missingFunctions.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))}");
      }

      if (invalidParameterNames.Count > 0)
      {
        messages.Add($"Invalid Postgres parameter naming (must start with p_): {string.Join(", ", invalidParameterNames.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))}");
      }

      throw new InvalidOperationException(
        $"Postgres mapping startup validation failed. {string.Join(" | ", messages)}");
    }
  }
}
