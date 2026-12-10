namespace Example.Core.Models
{
  public sealed class StoredProcedureMetadata
  {
    public StoredProcedureMetadata(
      string storedProcedureName,
      string schemaName,
      string routineName,
      StoredProcedureOperationKind operationKind)
    {
      StoredProcedureName = storedProcedureName;
      SchemaName = schemaName;
      RoutineName = routineName;
      OperationKind = operationKind;
      NormalizedRoutineKey = $"{schemaName}.{routineName}";
    }

    public string StoredProcedureName { get; }
    public string SchemaName { get; }
    public string RoutineName { get; }
    public string NormalizedRoutineKey { get; }
    public StoredProcedureOperationKind OperationKind { get; }
  }
}
