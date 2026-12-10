using Example.Core.Models;

namespace Example.Core.Interfaces
{
  public interface IStoredProcedureMetadataProvider
  {
    StoredProcedureMetadata GetByStoredProcedureName(string storedProcedureName);
    IReadOnlyCollection<StoredProcedureMetadata> GetAll();
  }
}
