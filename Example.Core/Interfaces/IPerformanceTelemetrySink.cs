using Example.Core.Models;

namespace Example.Core.Interfaces
{
  public interface IPerformanceTelemetrySink
  {
    void TrackDbOperation(PerformanceDbOperationTelemetry telemetry);
    void TrackHttpRequest(PerformanceHttpRequestTelemetry telemetry);
  }
}
