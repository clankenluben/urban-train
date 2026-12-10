using Example.Core.Models;

namespace Example.Core.Attributes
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
