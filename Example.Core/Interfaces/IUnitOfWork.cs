using Example.Core.Models;

namespace Example.Core.Interfaces
{
  public interface IUnitOfWork : IDisposable
  {
    StoredProcResponse<T> Query<T>(string storedProcedureName, object? parameters = null);
    StoredProcResponse<T> QueryForUser<T>(string extAuthId, string storedProcedureName, object? parameters = null);
    void Execute(string storedProcedureName, object? parameters = null);
    void Rollback();
  }
}
