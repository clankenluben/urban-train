namespace Example.Core.Models
{
  public static class PerformanceTelemetryFailureReasons
  {
    public const string ClientError = "client_error";
    public const string ServerError = "server_error";
    public const string Exception = "exception";
    public const string Cancelled = "cancelled";
    public const string Timeout = "timeout";
    public const string Rollback = "rollback";
    public const string NonSuccessResult = "non_success_result";
  }

  public static class PerformanceTelemetryLayers
  {
    public const string Database = "db";
    public const string Http = "http";
  }

  public sealed class PerformanceDbOperationTelemetry
  {
    public DateTime CapturedUtc { get; init; }
    public string RoutineName { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string OperationKind { get; init; } = string.Empty;
    public string OutcomeState { get; init; } = string.Empty;
    public double ElapsedMilliseconds { get; init; }
    public int RequestBytes { get; init; }
    public int ResponseBytes { get; init; }
    public int TotalBytes { get; init; }
    public string? ResultCode { get; init; }
    public int? TotalEntities { get; init; }
    public string? FailureReasonCategory { get; init; }
    public string? HttpMethod { get; init; }
    public string? RouteTemplate { get; init; }
  }

  public sealed class PerformanceHttpRequestTelemetry
  {
    public DateTime CapturedUtc { get; init; }
    public string Method { get; init; } = string.Empty;
    public string RouteTemplate { get; init; } = string.Empty;
    public int StatusCode { get; init; }
    public string OutcomeState { get; init; } = string.Empty;
    public double ElapsedMilliseconds { get; init; }
    public long RequestBytes { get; init; }
    public long ResponseBytes { get; init; }
    public long TotalBytes { get; init; }
    public string? FailureReasonCategory { get; init; }
  }
}
