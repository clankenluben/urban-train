namespace Example.Core.Interfaces
{
  public interface IDatabaseConnectionFactory
  {
    System.Data.IDbConnection CreateConnection();
    System.Data.IDbConnection CreateSqlServerConnection();
    System.Data.IDbConnection CreatePostgresConnection();
  }
}
