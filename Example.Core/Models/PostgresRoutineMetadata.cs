namespace Example.Core.Models
{
  public sealed class PostgresRoutineMetadata
  {
    public PostgresRoutineMetadata(
      string schemaName,
      string routineName,
      bool returnsVoid,
      IReadOnlyList<PostgresRoutineParameter> parameters)
    {
      SchemaName = schemaName;
      RoutineName = routineName;
      ReturnsVoid = returnsVoid;
      Parameters = parameters;
      NormalizedRoutineKey = $"{schemaName}.{routineName}";
    }

    public string SchemaName { get; }
    public string RoutineName { get; }
    public string NormalizedRoutineKey { get; }
    public bool ReturnsVoid { get; }
    public IReadOnlyList<PostgresRoutineParameter> Parameters { get; }
  }
}
