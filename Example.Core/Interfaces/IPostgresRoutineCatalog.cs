using Example.Core.Models;

namespace Example.Core.Interfaces
{
  public interface IPostgresRoutineCatalog
  {
    bool TryGetRoutine(string schemaName, string routineName, out PostgresRoutineMetadata? metadata);
    PostgresRoutineMetadata GetRoutineOrThrow(string schemaName, string routineName);
    IReadOnlyCollection<PostgresRoutineMetadata> GetAll();
  }
}
