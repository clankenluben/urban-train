using System.Collections.Concurrent;

namespace Example.Core.Context
{
  public sealed class RequestTelemetryState
  {
    public string HttpMethod { get; init; } = string.Empty;
    public string RouteTemplate { get; init; } = string.Empty;
    public bool IsSuppressed { get; init; }
  }

  public static class RequestTelemetryContext
  {
    private static readonly AsyncLocal<RequestTelemetryState?> CurrentRequestState = new();
    private static readonly AsyncLocal<int> SuppressionDepth = new();

    public static RequestTelemetryState? Current
    {
      get => CurrentRequestState.Value;
      set => CurrentRequestState.Value = value;
    }

    public static bool IsTelemetrySuppressed =>
      SuppressionDepth.Value > 0 || (CurrentRequestState.Value?.IsSuppressed ?? false);

    public static IDisposable BeginSuppression()
    {
      SuppressionDepth.Value++;
      return new SuppressionScope();
    }

    public static void Clear()
    {
      CurrentRequestState.Value = null;
    }

    private sealed class SuppressionScope : IDisposable
    {
      private bool _disposed;

      public void Dispose()
      {
        if (_disposed)
        {
          return;
        }

        if (SuppressionDepth.Value > 0)
        {
          SuppressionDepth.Value--;
        }

        _disposed = true;
      }
    }
  }
}
