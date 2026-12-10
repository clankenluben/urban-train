using Example.Core.Context;
using Example.Core.Factories;
using Example.Core.Interfaces;
using Example.Core.Models;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Data;

namespace Example.Core.Services
{
  public sealed class PerformanceTelemetrySink : IPerformanceTelemetrySink
  {
    private static readonly TimeSpan RetentionWindow = TimeSpan.FromDays(7);
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(15);
    private static readonly object CleanupLock = new();
    private static DateTime _lastCleanupUtc = DateTime.MinValue;

    private readonly IDatabaseConnectionFactory _databaseConnectionFactory;
    private readonly DatabaseRoutingOptions _routingOptions;
    private readonly ILogger<PerformanceTelemetrySink> _logger;

    public PerformanceTelemetrySink(
      IDatabaseConnectionFactory databaseConnectionFactory,
      DatabaseRoutingOptions routingOptions,
      ILogger<PerformanceTelemetrySink> logger)
    {
      _databaseConnectionFactory = databaseConnectionFactory ?? throw new ArgumentNullException(nameof(databaseConnectionFactory));
      _routingOptions = routingOptions ?? throw new ArgumentNullException(nameof(routingOptions));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void TrackDbOperation(PerformanceDbOperationTelemetry telemetry)
    {
      if (telemetry is null || RequestTelemetryContext.IsTelemetrySuppressed || !CanWriteTelemetry())
      {
        return;
      }

      try
      {
        using var _ = RequestTelemetryContext.BeginSuppression();
        TryCleanupExpiredRows();

        using var connection = OpenTelemetryConnection();
        connection.Execute(
          @"insert into ""Example"".""PerformanceDbOperationLog""
          (
            ""CapturedUtc"",
            ""RoutineName"",
            ""Provider"",
            ""OperationKind"",
            ""OutcomeState"",
            ""ElapsedMilliseconds"",
            ""RequestBytes"",
            ""ResponseBytes"",
            ""TotalBytes"",
            ""ResultCode"",
            ""TotalEntities"",
            ""FailureReasonCategory"",
            ""HttpMethod"",
            ""RouteTemplate""
          )
          values
          (
            @CapturedUtc,
            @RoutineName,
            @Provider,
            @OperationKind,
            @OutcomeState,
            @ElapsedMilliseconds,
            @RequestBytes,
            @ResponseBytes,
            @TotalBytes,
            @ResultCode,
            @TotalEntities,
            @FailureReasonCategory,
            @HttpMethod,
            @RouteTemplate
          );",
          telemetry);
      }
      catch (Exception exception)
      {
        _logger.LogWarning(exception, "Failed to persist database performance telemetry for routine {RoutineName}.", telemetry.RoutineName);
      }
    }

    public void TrackHttpRequest(PerformanceHttpRequestTelemetry telemetry)
    {
      if (telemetry is null || !CanWriteTelemetry())
      {
        return;
      }

      try
      {
        using var _ = RequestTelemetryContext.BeginSuppression();
        TryCleanupExpiredRows();

        using var connection = OpenTelemetryConnection();
        connection.Execute(
          @"insert into ""Example"".""PerformanceHttpRequestLog""
          (
            ""CapturedUtc"",
            ""Method"",
            ""RouteTemplate"",
            ""StatusCode"",
            ""OutcomeState"",
            ""ElapsedMilliseconds"",
            ""RequestBytes"",
            ""ResponseBytes"",
            ""TotalBytes"",
            ""FailureReasonCategory""
          )
          values
          (
            @CapturedUtc,
            @Method,
            @RouteTemplate,
            @StatusCode,
            @OutcomeState,
            @ElapsedMilliseconds,
            @RequestBytes,
            @ResponseBytes,
            @TotalBytes,
            @FailureReasonCategory
          );",
          telemetry);
      }
      catch (Exception exception)
      {
        _logger.LogWarning(exception, "Failed to persist HTTP performance telemetry for route {RouteTemplate}.", telemetry.RouteTemplate);
      }
    }

    private bool CanWriteTelemetry()
    {
      return !string.IsNullOrWhiteSpace(_routingOptions.PostgresConnectionString);
    }

    private IDbConnection OpenTelemetryConnection()
    {
      var connection = _databaseConnectionFactory.CreatePostgresConnection();
      connection.Open();
      return connection;
    }

    private void TryCleanupExpiredRows()
    {
      var nowUtc = DateTime.UtcNow;
      if (nowUtc - _lastCleanupUtc < CleanupInterval)
      {
        return;
      }

      lock (CleanupLock)
      {
        if (nowUtc - _lastCleanupUtc < CleanupInterval)
        {
          return;
        }

        var cutoffUtc = nowUtc - RetentionWindow;

        using var connection = OpenTelemetryConnection();
        connection.Execute(
          @"delete from ""Example"".""PerformanceDbOperationLog""
          where ""CapturedUtc"" < @CutoffUtc;

          delete from ""Example"".""PerformanceHttpRequestLog""
          where ""CapturedUtc"" < @CutoffUtc;",
          new { CutoffUtc = cutoffUtc });

        _lastCleanupUtc = nowUtc;
      }
    }
  }
}
