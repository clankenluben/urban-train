namespace Example.DataModel
{
  [AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
  public sealed class StoredProcedureOperationAttribute : Attribute
  {
    public StoredProcedureOperationAttribute(StoredProcedureOperationType operationType)
    {
      OperationType = operationType;
    }

    public StoredProcedureOperationType OperationType { get; }
  }
}
