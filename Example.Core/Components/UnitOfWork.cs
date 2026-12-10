using Example.Core.Context;
using Example.Core.Interfaces;
using Example.Core.Models;
using Dapper;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Example.Core.Components
{
  public class UnitOfWork : IUnitOfWork
  {
    private readonly IDbConnection? _sqlServerConnection;
    private readonly IDbConnection? _postgresConnection;
    private readonly IDbConnection _primaryConnection;
    private readonly IDbConnection? _secondaryConnection;
    private readonly IDbTransaction _primaryTransaction;
    private readonly DatabaseProvider _primaryProvider;
    private readonly DatabaseProvider _readProvider;
    private readonly bool _enableDualWrite;
    private readonly SecondaryWriteFailureMode _secondaryWriteFailureMode;
    private readonly IStoredProcedureMetadataProvider _storedProcedureMetadataProvider;
    private readonly IPostgresRoutineCatalog _postgresRoutineCatalog;
    private readonly IPerformanceTelemetrySink _performanceTelemetrySink;
    private readonly ILogger<UnitOfWork> _logger;
    private readonly List<PendingDbOperationTelemetry> _pendingDbOperations = new();
    private bool _disposed;
    private bool _rolledBack;

    public UnitOfWork(
      IDbConnection? sqlServerConnection,
      IDbConnection? postgresConnection,
      IStoredProcedureMetadataProvider storedProcedureMetadataProvider,
      IPostgresRoutineCatalog postgresRoutineCatalog,
      IPerformanceTelemetrySink performanceTelemetrySink,
      DatabaseRoutingOptions routingOptions,
      ILogger<UnitOfWork> logger)
    {
      _sqlServerConnection = sqlServerConnection;
      _postgresConnection = postgresConnection;
      _storedProcedureMetadataProvider = storedProcedureMetadataProvider ?? throw new ArgumentNullException(nameof(storedProcedureMetadataProvider));
      _postgresRoutineCatalog = postgresRoutineCatalog ?? throw new ArgumentNullException(nameof(postgresRoutineCatalog));
      _performanceTelemetrySink = performanceTelemetrySink ?? throw new ArgumentNullException(nameof(performanceTelemetrySink));
      routingOptions = routingOptions ?? throw new ArgumentNullException(nameof(routingOptions));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));

      if (routingOptions.RequiresSqlServerConnection && _sqlServerConnection is null)
      {
        throw new InvalidOperationException("SQL Server connection is required for the current database routing mode.");
      }

      if (routingOptions.RequiresPostgresConnection && _postgresConnection is null)
      {
        throw new InvalidOperationException("Postgres connection is required for the current database routing mode.");
      }

      _primaryProvider = routingOptions.WritePrimary;
      _readProvider = routingOptions.ReadSource;
      _enableDualWrite = routingOptions.EnableDualWrite;
      _secondaryWriteFailureMode = routingOptions.SecondaryWriteFailureMode;

      if (_sqlServerConnection is not null)
      {
        _sqlServerConnection.Open();
      }

      if (_postgresConnection is not null)
      {
        _postgresConnection.Open();
      }

      _primaryConnection = ResolveConnection(_primaryProvider);
      _primaryTransaction = _primaryConnection.BeginTransaction();

      if (_enableDualWrite)
      {
        var secondaryProvider = _primaryProvider == DatabaseProvider.SqlServer
          ? DatabaseProvider.Postgres
          : DatabaseProvider.SqlServer;

        _secondaryConnection = ResolveConnection(secondaryProvider);
      }
    }

    public StoredProcResponse<T> Query<T>(string storedProcedureName, object? parameters = null)
    {
      var parameterBag = BuildParameterBag(parameters);
      var result = QueryInternal<T>(storedProcedureName, parameterBag);

      if (UnitOfWorkContext.ThrowOnNotSuccess && !result.IsSuccess)
      {
        throw new InvalidOperationException(
          $"Stored procedure '{storedProcedureName}' returned a non-success status code and ThrowOnNotSuccess is enabled.");
      }

      return result;
    }

    public StoredProcResponse<T> QueryForUser<T>(string extAuthId, string storedProcedureName, object? parameters = null)
    {
      var parameterBag = BuildParameterBag(parameters);
      parameterBag["ExtAuthId"] = extAuthId;

      var result = QueryInternal<T>(storedProcedureName, parameterBag);

      if (UnitOfWorkContext.ThrowOnNotSuccess && !result.IsSuccess)
      {
        throw new InvalidOperationException(
          $"Stored procedure '{storedProcedureName}' returned a non-success status code and ThrowOnNotSuccess is enabled.");
      }

      return result;
    }

    public void Execute(string storedProcedureName, object? parameters = null)
    {
      var parameterBag = BuildParameterBag(parameters);
      var metadata = _storedProcedureMetadataProvider.GetByStoredProcedureName(storedProcedureName);

      var routeProvider = metadata.OperationKind == StoredProcedureOperationKind.Read
        ? _readProvider
        : _primaryProvider;
      var requestBytes = CalculatePayloadBytes(parameterBag);
      var stopwatch = Stopwatch.StartNew();
      string? failureReasonCategory = null;

      try
      {
        ExecuteOnProvider(routeProvider, metadata, parameterBag, usePrimaryTransaction: routeProvider == _primaryProvider);

        if (metadata.OperationKind == StoredProcedureOperationKind.Write && _enableDualWrite && _secondaryConnection is not null)
        {
          ExecuteSecondaryWrite(metadata, parameterBag);
        }
      }
      catch (Exception exception)
      {
        failureReasonCategory = ClassifyFailureReason(exception);
        throw;
      }
      finally
      {
        stopwatch.Stop();
        QueueTelemetry(
          metadata.StoredProcedureName,
          routeProvider,
          metadata.OperationKind,
          stopwatch.Elapsed.TotalMilliseconds,
          requestBytes,
          responseBytes: 0,
          resultCode: null,
          totalEntities: null,
          failureReasonCategory);
      }
    }

    private StoredProcResponse<T> QueryInternal<T>(string storedProcedureName, IReadOnlyDictionary<string, object?> parameterBag)
    {
      var metadata = _storedProcedureMetadataProvider.GetByStoredProcedureName(storedProcedureName);

      var routeProvider = metadata.OperationKind == StoredProcedureOperationKind.Read
        ? _readProvider
        : _primaryProvider;
      var requestBytes = CalculatePayloadBytes(parameterBag);
      var stopwatch = Stopwatch.StartNew();
      StoredProcResponse<T>? primaryResponse = null;
      var responseBytes = 0;
      string? failureReasonCategory = null;

      try
      {
        var primaryResult = QueryOnProvider<T>(routeProvider, metadata, storedProcedureName, parameterBag, usePrimaryTransaction: routeProvider == _primaryProvider);
        primaryResponse = primaryResult.Response;
        responseBytes = primaryResult.ResponseBytes;

        if (metadata.OperationKind == StoredProcedureOperationKind.Write && _enableDualWrite && _secondaryConnection is not null)
        {
          ExecuteSecondaryWrite(metadata, parameterBag, primaryResult.Response);
        }

        if (!primaryResult.Response.IsSuccess)
        {
          failureReasonCategory = PerformanceTelemetryFailureReasons.NonSuccessResult;
        }

        return primaryResult.Response;
      }
      catch (Exception exception)
      {
        failureReasonCategory ??= ClassifyFailureReason(exception);
        throw;
      }
      finally
      {
        stopwatch.Stop();
        QueueTelemetry(
          metadata.StoredProcedureName,
          routeProvider,
          metadata.OperationKind,
          stopwatch.Elapsed.TotalMilliseconds,
          requestBytes,
          responseBytes,
          primaryResponse?.ResultCode.ToString(),
          primaryResponse?.TotalEntities,
          failureReasonCategory);
      }
    }

    private QueryExecutionResult<T> QueryOnProvider<T>(
      DatabaseProvider provider,
      StoredProcedureMetadata metadata,
      string storedProcedureName,
      IReadOnlyDictionary<string, object?> parameterBag,
      bool usePrimaryTransaction)
    {
      return provider == DatabaseProvider.SqlServer
        ? QuerySqlServer<T>(storedProcedureName, parameterBag, usePrimaryTransaction)
        : QueryPostgres<T>(metadata, parameterBag, usePrimaryTransaction);
    }

    private QueryExecutionResult<T> QuerySqlServer<T>(
      string storedProcedureName,
      IReadOnlyDictionary<string, object?> parameterBag,
      bool usePrimaryTransaction)
    {
      var rows = ResolveConnection(DatabaseProvider.SqlServer)
        .Query<StoredProcResponseBase>(
          storedProcedureName,
          ToDynamicParameters(parameterBag),
          usePrimaryTransaction ? _primaryTransaction : null,
          commandType: CommandType.StoredProcedure)
        .ToList();

      if (rows.Count == 0)
      {
        return new QueryExecutionResult<T>(new StoredProcResponse<T>(ResultCode.BadRequest, default), 0);
      }

      return BuildResponse<T>(rows[0]);
    }

    private QueryExecutionResult<T> QueryPostgres<T>(
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag,
      bool usePrimaryTransaction)
    {
      var invocation = BuildPostgresInvocation(metadata, parameterBag, forExecute: false);

      var row = ResolveConnection(DatabaseProvider.Postgres)
        .QueryFirstOrDefault(
          invocation.Sql,
          invocation.Parameters,
          usePrimaryTransaction ? _primaryTransaction : null,
          commandType: CommandType.Text);

      if (row is null)
      {
        return new QueryExecutionResult<T>(new StoredProcResponse<T>(ResultCode.BadRequest, default), 0);
      }

      var raw = BuildRawResponse(row);
      return BuildResponse<T>(raw);
    }

    private void ExecuteOnProvider(
      DatabaseProvider provider,
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag,
      bool usePrimaryTransaction)
    {
      if (provider == DatabaseProvider.SqlServer)
      {
        ResolveConnection(DatabaseProvider.SqlServer).Execute(
          metadata.StoredProcedureName,
          ToDynamicParameters(parameterBag),
          usePrimaryTransaction ? _primaryTransaction : null,
          commandType: CommandType.StoredProcedure);

        return;
      }

      var invocation = BuildPostgresInvocation(metadata, parameterBag, forExecute: true);

      ResolveConnection(DatabaseProvider.Postgres)
        .Execute(
          invocation.Sql,
          invocation.Parameters,
          usePrimaryTransaction ? _primaryTransaction : null,
          commandType: CommandType.Text);
    }

    private void ExecuteSecondaryWrite(
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag)
    {
      ExecuteSecondaryWriteInternal(metadata, parameterBag, expectedResultCode: null, expectedTotalEntities: null);
    }

    private void ExecuteSecondaryWrite<T>(
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag,
      StoredProcResponse<T> primaryResponse)
    {
      ExecuteSecondaryWriteInternal(
        metadata,
        parameterBag,
        expectedResultCode: primaryResponse.ResultCode,
        expectedTotalEntities: primaryResponse.TotalEntities);
    }

    private void ExecuteSecondaryWriteInternal(
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag,
      ResultCode? expectedResultCode,
      int? expectedTotalEntities)
    {
      if (_secondaryConnection is null)
      {
        return;
      }

      var secondaryProvider = _primaryProvider == DatabaseProvider.SqlServer
        ? DatabaseProvider.Postgres
        : DatabaseProvider.SqlServer;

      try
      {
        if (expectedResultCode is null)
        {
          ExecuteOnProvider(secondaryProvider, metadata, parameterBag, usePrimaryTransaction: false);
          return;
        }

        var secondaryResponse = secondaryProvider == DatabaseProvider.SqlServer
          ? QuerySqlServer<object>(metadata.StoredProcedureName, parameterBag, usePrimaryTransaction: false)
          : QueryPostgres<object>(metadata, parameterBag, usePrimaryTransaction: false);

        if (!secondaryResponse.Response.IsSuccess)
        {
          _logger.LogWarning(
            "Secondary write returned non-success for operation {Operation}. PrimaryProvider={PrimaryProvider} SecondaryProvider={SecondaryProvider} SecondaryResult={SecondaryResultCode}",
            metadata.StoredProcedureName,
            _primaryProvider,
            secondaryProvider,
            secondaryResponse.Response.ResultCode);

          return;
        }

        if (secondaryResponse.Response.ResultCode != expectedResultCode.Value
          || secondaryResponse.Response.TotalEntities != expectedTotalEntities.GetValueOrDefault())
        {
          _logger.LogWarning(
            "Secondary write mismatch for operation {Operation}. PrimaryProvider={PrimaryProvider} SecondaryProvider={SecondaryProvider} PrimaryResult={PrimaryResultCode} SecondaryResult={SecondaryResultCode} PrimaryTotalEntities={PrimaryTotalEntities} SecondaryTotalEntities={SecondaryTotalEntities}",
            metadata.StoredProcedureName,
            _primaryProvider,
            secondaryProvider,
            expectedResultCode.Value,
            secondaryResponse.Response.ResultCode,
            expectedTotalEntities.GetValueOrDefault(),
            secondaryResponse.Response.TotalEntities);
        }
      }
      catch (Exception exception)
      {
        if (_secondaryWriteFailureMode == SecondaryWriteFailureMode.LogOnly)
        {
          _logger.LogError(
            exception,
            "Secondary write failed for operation {Operation}. PrimaryProvider={PrimaryProvider} SecondaryProvider={SecondaryProvider}. ParameterNames={ParameterNames}",
            metadata.StoredProcedureName,
            _primaryProvider,
            secondaryProvider,
            string.Join(",", parameterBag.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)));

          return;
        }

        throw;
      }
    }

    private PostgresInvocation BuildPostgresInvocation(
      StoredProcedureMetadata metadata,
      IReadOnlyDictionary<string, object?> parameterBag,
      bool forExecute)
    {
      var routine = _postgresRoutineCatalog.GetRoutineOrThrow(metadata.SchemaName, metadata.RoutineName);
      var normalizedParameters = BuildNormalizedParameterLookup(parameterBag);
      var invocationParameters = new DynamicParameters();
      var argumentSegments = new List<string>();
      var argumentIndex = 0;

      foreach (var parameter in routine.Parameters)
      {
        var normalizedParameterName = NormalizeParameterName(parameter.Name);

        if (!normalizedParameters.TryGetValue(normalizedParameterName, out var value))
        {
          if (parameter.HasDefault)
          {
            continue;
          }

          throw new InvalidOperationException(
            $"Missing required parameter '{parameter.Name}' for Postgres function '{routine.SchemaName}.{routine.RoutineName}'.");
        }

        argumentIndex++;
        var argumentName = $"arg{argumentIndex}";

        invocationParameters.Add(argumentName, value);
        argumentSegments.Add($"{QuoteIdentifier(parameter.Name)} => @{argumentName}");
      }

      var qualifiedRoutineName = $"{QuoteIdentifier(routine.SchemaName)}.{QuoteIdentifier(routine.RoutineName)}";
      var arguments = string.Join(", ", argumentSegments);

      var sql = routine.ReturnsVoid
        ? $"select {qualifiedRoutineName}({arguments});"
        : $"select * from {qualifiedRoutineName}({arguments});";

      if (forExecute && !routine.ReturnsVoid)
      {
        sql = $"select * from {qualifiedRoutineName}({arguments});";
      }

      return new PostgresInvocation(sql, invocationParameters);
    }

    private static IReadOnlyDictionary<string, object?> BuildNormalizedParameterLookup(
      IReadOnlyDictionary<string, object?> parameterBag)
    {
      var normalized = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

      foreach (var (name, value) in parameterBag)
      {
        normalized[NormalizeParameterName(name)] = value;
      }

      return normalized;
    }

    private static string NormalizeParameterName(string parameterName)
    {
      if (parameterName.StartsWith("p_", StringComparison.OrdinalIgnoreCase))
      {
        parameterName = parameterName[2..];
      }

      return parameterName
        .Replace("_", string.Empty, StringComparison.Ordinal)
        .Trim()
        .ToLowerInvariant();
    }

    private static string QuoteIdentifier(string identifier)
    {
      return $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private IDbConnection ResolveConnection(DatabaseProvider provider)
    {
      return provider switch
      {
        DatabaseProvider.SqlServer => _sqlServerConnection
          ?? throw new InvalidOperationException("SQL Server connection is not configured for current routing mode."),
        DatabaseProvider.Postgres => _postgresConnection
          ?? throw new InvalidOperationException("Postgres connection is not configured for current routing mode."),
        _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.")
      };
    }

    private static Dictionary<string, object?> BuildParameterBag(object? parameters)
    {
      var bag = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

      if (parameters is null)
      {
        return bag;
      }

      if (parameters is DynamicParameters dynamicParameters)
      {
        foreach (var parameterName in dynamicParameters.ParameterNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
          bag[parameterName] = dynamicParameters.Get<dynamic>(parameterName);
        }

        return bag;
      }

      if (parameters is IReadOnlyDictionary<string, object?> readOnlyDictionary)
      {
        foreach (var (key, value) in readOnlyDictionary)
        {
          bag[key] = value;
        }

        return bag;
      }

      if (parameters is IDictionary<string, object?> dictionary)
      {
        foreach (var (key, value) in dictionary)
        {
          bag[key] = value;
        }

        return bag;
      }

      if (parameters is IDictionary<string, object> dictionaryWithoutNullable)
      {
        foreach (var (key, value) in dictionaryWithoutNullable)
        {
          bag[key] = value;
        }

        return bag;
      }

      foreach (var property in parameters.GetType().GetProperties())
      {
        if (!property.CanRead || property.GetIndexParameters().Length > 0)
        {
          continue;
        }

        bag[property.Name] = property.GetValue(parameters);
      }

      return bag;
    }

    private static DynamicParameters ToDynamicParameters(IReadOnlyDictionary<string, object?> parameterBag)
    {
      var parameters = new DynamicParameters();

      foreach (var (name, value) in parameterBag)
      {
        parameters.Add(name, value);
      }

      return parameters;
    }

    private static StoredProcResponseBase BuildRawResponse(object row)
    {
      var values = ToDictionary(row);

      return new StoredProcResponseBase
      {
        Data = GetString(values, "Data"),
        TotalEntities = GetInt32(values, "TotalEntities") ?? GetInt32(values, "TotalCount") ?? 0,
        StatusCode = GetInt32(values, "StatusCode"),
        ResultCode = GetString(values, "ResultCode")
      };
    }

    private static IReadOnlyDictionary<string, object?> ToDictionary(object row)
    {
      var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

      if (row is IDictionary<string, object?> nullableDictionary)
      {
        foreach (var (key, value) in nullableDictionary)
        {
          values[key] = value;
        }

        return values;
      }

      if (row is IDictionary<string, object> dictionary)
      {
        foreach (var (key, value) in dictionary)
        {
          values[key] = value;
        }

        return values;
      }

      foreach (var property in row.GetType().GetProperties())
      {
        if (!property.CanRead || property.GetIndexParameters().Length > 0)
        {
          continue;
        }

        values[property.Name] = property.GetValue(row);
      }

      return values;
    }

    private static string GetString(IReadOnlyDictionary<string, object?> values, string key)
    {
      if (!values.TryGetValue(key, out var raw) || raw is null || raw is DBNull)
      {
        return string.Empty;
      }

      return raw.ToString() ?? string.Empty;
    }

    private static int? GetInt32(IReadOnlyDictionary<string, object?> values, string key)
    {
      if (!values.TryGetValue(key, out var raw) || raw is null || raw is DBNull)
      {
        return null;
      }

      return raw switch
      {
        int intValue => intValue,
        long longValue => (int)longValue,
        short shortValue => shortValue,
        byte byteValue => byteValue,
        _ when int.TryParse(raw.ToString(), out var parsed) => parsed,
        _ => null
      };
    }

    private QueryExecutionResult<T> BuildResponse<T>(StoredProcResponseBase raw)
    {
      var statusCode = ParseResultCode(raw);
      T? dataObject = default;

      if (!string.IsNullOrWhiteSpace(raw.Data))
      {
        dataObject = JsonSerializer.Deserialize<T>(raw.Data);
      }

      var response = new StoredProcResponse<T>(statusCode, dataObject)
      {
        TotalEntities = raw.TotalEntities
      };
      return new QueryExecutionResult<T>(response, CalculatePayloadBytes(raw.Data));
    }

    private static ResultCode ParseResultCode(StoredProcResponseBase raw)
    {
      if (raw.StatusCode.HasValue)
      {
        return (ResultCode)raw.StatusCode.Value;
      }

      if (string.IsNullOrWhiteSpace(raw.ResultCode))
      {
        return ResultCode.BadRequest;
      }

      if (int.TryParse(raw.ResultCode, out var statusCodeInt))
      {
        return (ResultCode)statusCodeInt;
      }

      if (Enum.TryParse<ResultCode>(raw.ResultCode, ignoreCase: true, out var parsed))
      {
        return parsed;
      }

      return ResultCode.BadRequest;
    }

    public void Rollback()
    {
      if (_disposed)
      {
        return;
      }

      if (_rolledBack)
      {
        return;
      }

      _primaryTransaction.Rollback();
      _rolledBack = true;
    }

    public void Dispose()
    {
      if (_disposed)
      {
        return;
      }

      try
      {
        if (!_rolledBack)
        {
          try
          {
            _primaryTransaction.Commit();
          }
          catch
          {
            _rolledBack = true;
            throw;
          }
        }
      }
      finally
      {
        FlushPendingTelemetry();
        _primaryTransaction.Dispose();
        CloseConnection(_sqlServerConnection);
        CloseConnection(_postgresConnection);
        _disposed = true;
      }
    }

    private void QueueTelemetry(
      string routineName,
      DatabaseProvider provider,
      StoredProcedureOperationKind operationKind,
      double elapsedMilliseconds,
      int requestBytes,
      int responseBytes,
      string? resultCode,
      int? totalEntities,
      string? failureReasonCategory)
    {
      if (RequestTelemetryContext.IsTelemetrySuppressed)
      {
        return;
      }

      _pendingDbOperations.Add(
        new PendingDbOperationTelemetry(
          DateTime.UtcNow,
          routineName,
          provider.ToString(),
          operationKind.ToString(),
          elapsedMilliseconds,
          requestBytes,
          responseBytes,
          resultCode,
          totalEntities,
          failureReasonCategory,
          RequestTelemetryContext.Current?.HttpMethod,
          RequestTelemetryContext.Current?.RouteTemplate));
    }

    private void FlushPendingTelemetry()
    {
      if (_pendingDbOperations.Count == 0)
      {
        return;
      }

      var outcomeState = _rolledBack ? "rolled_back" : "committed";
      var fallbackFailureReason = _rolledBack ? PerformanceTelemetryFailureReasons.Rollback : null;

      foreach (var pending in _pendingDbOperations)
      {
        _performanceTelemetrySink.TrackDbOperation(
          new PerformanceDbOperationTelemetry
          {
            CapturedUtc = pending.CapturedUtc,
            RoutineName = pending.RoutineName,
            Provider = pending.Provider,
            OperationKind = pending.OperationKind,
            OutcomeState = outcomeState,
            ElapsedMilliseconds = pending.ElapsedMilliseconds,
            RequestBytes = pending.RequestBytes,
            ResponseBytes = pending.ResponseBytes,
            TotalBytes = pending.RequestBytes + pending.ResponseBytes,
            ResultCode = pending.ResultCode,
            TotalEntities = pending.TotalEntities,
            FailureReasonCategory = pending.FailureReasonCategory ?? fallbackFailureReason,
            HttpMethod = pending.HttpMethod,
            RouteTemplate = pending.RouteTemplate
          });
      }

      _pendingDbOperations.Clear();
    }

    private static int CalculatePayloadBytes(IReadOnlyDictionary<string, object?> parameterBag)
    {
      try
      {
        var json = JsonSerializer.Serialize(parameterBag);
        return CalculatePayloadBytes(json);
      }
      catch
      {
        return 0;
      }
    }

    private static int CalculatePayloadBytes(string? payload)
    {
      return string.IsNullOrWhiteSpace(payload) ? 0 : Encoding.UTF8.GetByteCount(payload);
    }

    private static string ClassifyFailureReason(Exception exception)
    {
      return exception switch
      {
        TimeoutException => PerformanceTelemetryFailureReasons.Timeout,
        OperationCanceledException => PerformanceTelemetryFailureReasons.Cancelled,
        _ => PerformanceTelemetryFailureReasons.Exception
      };
    }

    private static void CloseConnection(IDbConnection? connection)
    {
      if (connection is null)
      {
        return;
      }

      if (connection.State == ConnectionState.Open)
      {
        connection.Close();
      }

      connection.Dispose();
    }

    private sealed class PostgresInvocation
    {
      public PostgresInvocation(string sql, DynamicParameters parameters)
      {
        Sql = sql;
        Parameters = parameters;
      }

      public string Sql { get; }
      public DynamicParameters Parameters { get; }
    }

    private sealed class QueryExecutionResult<T>
    {
      public QueryExecutionResult(StoredProcResponse<T> response, int responseBytes)
      {
        Response = response;
        ResponseBytes = responseBytes;
      }

      public StoredProcResponse<T> Response { get; }
      public int ResponseBytes { get; }
    }

    private sealed class PendingDbOperationTelemetry
    {
      public PendingDbOperationTelemetry(
        DateTime capturedUtc,
        string routineName,
        string provider,
        string operationKind,
        double elapsedMilliseconds,
        int requestBytes,
        int responseBytes,
        string? resultCode,
        int? totalEntities,
        string? failureReasonCategory,
        string? httpMethod,
        string? routeTemplate)
      {
        CapturedUtc = capturedUtc;
        RoutineName = routineName;
        Provider = provider;
        OperationKind = operationKind;
        ElapsedMilliseconds = elapsedMilliseconds;
        RequestBytes = requestBytes;
        ResponseBytes = responseBytes;
        ResultCode = resultCode;
        TotalEntities = totalEntities;
        FailureReasonCategory = failureReasonCategory;
        HttpMethod = httpMethod;
        RouteTemplate = routeTemplate;
      }

      public DateTime CapturedUtc { get; }
      public string RoutineName { get; }
      public string Provider { get; }
      public string OperationKind { get; }
      public double ElapsedMilliseconds { get; }
      public int RequestBytes { get; }
      public int ResponseBytes { get; }
      public string? ResultCode { get; }
      public int? TotalEntities { get; }
      public string? FailureReasonCategory { get; }
      public string? HttpMethod { get; }
      public string? RouteTemplate { get; }
    }
  }
}
