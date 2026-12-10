using Example.Core.Interfaces;
using Example.Core.Models;
using Dapper;
using Npgsql;

namespace Example.Core.Services
{
  public sealed class PostgresRoutineCatalog : IPostgresRoutineCatalog
  {
    private readonly IDatabaseConnectionFactory _databaseConnectionFactory;
    private readonly DatabaseRoutingOptions _routingOptions;
    private readonly Lazy<IReadOnlyDictionary<string, PostgresRoutineMetadata>> _metadataByKey;

    public PostgresRoutineCatalog(
      IDatabaseConnectionFactory databaseConnectionFactory,
      DatabaseRoutingOptions routingOptions)
    {
      _databaseConnectionFactory = databaseConnectionFactory;
      _routingOptions = routingOptions;
      _metadataByKey = new Lazy<IReadOnlyDictionary<string, PostgresRoutineMetadata>>(
        LoadRoutineMetadata,
        LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public bool TryGetRoutine(string schemaName, string routineName, out PostgresRoutineMetadata? metadata)
    {
      var key = BuildKey(schemaName, routineName);
      var exists = _metadataByKey.Value.TryGetValue(key, out var resolved);
      metadata = resolved;
      return exists;
    }

    public PostgresRoutineMetadata GetRoutineOrThrow(string schemaName, string routineName)
    {
      if (TryGetRoutine(schemaName, routineName, out var metadata) && metadata is not null)
      {
        return metadata;
      }

      throw new InvalidOperationException(
        $"Postgres function not found for routine '{schemaName}.{routineName}'.");
    }

    public IReadOnlyCollection<PostgresRoutineMetadata> GetAll()
    {
      return _metadataByKey.Value.Values.ToList();
    }

    private IReadOnlyDictionary<string, PostgresRoutineMetadata> LoadRoutineMetadata()
    {
      if (!_routingOptions.RequiresPostgresConnection)
      {
        return new Dictionary<string, PostgresRoutineMetadata>(StringComparer.OrdinalIgnoreCase);
      }

      using var connection = _databaseConnectionFactory.CreatePostgresConnection() as NpgsqlConnection
        ?? throw new InvalidOperationException("Failed to create PostgreSQL connection.");

      connection.Open();

      const string sql = @"
select
  n.nspname as ""SchemaName"",
  p.proname as ""RoutineName"",
  p.pronargs as ""InputArgCount"",
  p.pronargdefaults as ""DefaultArgCount"",
  t.typname as ""ReturnTypeName"",
  p.proretset as ""ReturnSet"",
  coalesce(p.proargnames, array[]::text[]) as ""ArgNames"",
  coalesce(
    (
      select array_agg(mode::text)
      from unnest(p.proargmodes) as mode
    ),
    array[]::text[]
  ) as ""ArgModes""
from pg_proc p
inner join pg_namespace n
  on n.oid = p.pronamespace
inner join pg_type t
  on t.oid = p.prorettype
where n.nspname = @SchemaName
order by p.proname;";

      var rows = connection.Query<RoutineRow>(sql, new { SchemaName = "Example" }).ToList();

      var metadataByKey = new Dictionary<string, PostgresRoutineMetadata>(StringComparer.OrdinalIgnoreCase);

      foreach (var row in rows)
      {
        var parameters = BuildParameters(row);
        var metadata = new PostgresRoutineMetadata(
          row.SchemaName,
          row.RoutineName,
          returnsVoid: string.Equals(row.ReturnTypeName, "void", StringComparison.OrdinalIgnoreCase),
          parameters);

        var key = BuildKey(metadata.SchemaName, metadata.RoutineName);
        if (metadataByKey.ContainsKey(key))
        {
          throw new InvalidOperationException(
            $"Multiple Postgres function overloads found for '{metadata.SchemaName}.{metadata.RoutineName}'. Overloads are not supported.");
        }

        metadataByKey[key] = metadata;
      }

      return metadataByKey;
    }

    private static IReadOnlyList<PostgresRoutineParameter> BuildParameters(RoutineRow row)
    {
      var inputNames = new List<string>();

      if (row.ArgModes is null || row.ArgModes.Length == 0)
      {
        for (var i = 0; i < row.InputArgCount; i++)
        {
          var name = i < row.ArgNames.Length ? row.ArgNames[i] : null;
          inputNames.Add(name ?? string.Empty);
        }
      }
      else
      {
        var inputCount = 0;

        for (var i = 0; i < row.ArgModes.Length; i++)
        {
          var mode = row.ArgModes[i];
          if (!IsInputMode(mode))
          {
            continue;
          }

          inputCount++;
          if (inputCount > row.InputArgCount)
          {
            continue;
          }

          var name = i < row.ArgNames.Length ? row.ArgNames[i] : null;
          inputNames.Add(name ?? string.Empty);
        }
      }

      if (inputNames.Count != row.InputArgCount)
      {
        throw new InvalidOperationException(
          $"Failed to resolve parameter names for Postgres function '{row.SchemaName}.{row.RoutineName}'.");
      }

      var parameters = new List<PostgresRoutineParameter>(inputNames.Count);
      var defaultStartIndex = Math.Max(0, inputNames.Count - row.DefaultArgCount);

      for (var i = 0; i < inputNames.Count; i++)
      {
        var parameterName = inputNames[i];
        if (string.IsNullOrWhiteSpace(parameterName))
        {
          throw new InvalidOperationException(
            $"Postgres function '{row.SchemaName}.{row.RoutineName}' has unnamed input parameters. Named parameters are required.");
        }

        var hasDefault = i >= defaultStartIndex;
        parameters.Add(new PostgresRoutineParameter(parameterName, hasDefault));
      }

      return parameters;
    }

    private static bool IsInputMode(string? mode)
    {
      return string.Equals(mode, "i", StringComparison.OrdinalIgnoreCase)
        || string.Equals(mode, "b", StringComparison.OrdinalIgnoreCase)
        || string.Equals(mode, "v", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildKey(string schemaName, string routineName)
    {
      return $"{schemaName}.{routineName}";
    }

    private sealed class RoutineRow
    {
      public string SchemaName { get; set; } = string.Empty;
      public string RoutineName { get; set; } = string.Empty;
      public int InputArgCount { get; set; }
      public int DefaultArgCount { get; set; }
      public string ReturnTypeName { get; set; } = string.Empty;
      public bool ReturnSet { get; set; }
      public string[] ArgNames { get; set; } = Array.Empty<string>();
      public string[] ArgModes { get; set; } = Array.Empty<string>();
    }
  }
}
