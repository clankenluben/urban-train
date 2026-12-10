using Example.Core.Interfaces;
using Example.Core.Models;
using Npgsql;
using System.Data;
using System.Data.SqlClient;

namespace Example.Core.Factories
{
  public class DatabaseConnectionFactory : IDatabaseConnectionFactory
  {
    private readonly DatabaseRoutingOptions _options;

    public DatabaseConnectionFactory(DatabaseRoutingOptions options)
    {
      _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public IDbConnection CreateConnection()
    {
      return _options.WritePrimary switch
      {
        DatabaseProvider.SqlServer => CreateSqlServerConnection(),
        DatabaseProvider.Postgres => CreatePostgresConnection(),
        _ => throw new ArgumentOutOfRangeException(
          nameof(_options.WritePrimary),
          _options.WritePrimary,
          "Unsupported database provider.")
      };
    }

    public IDbConnection CreateSqlServerConnection()
    {
      if (string.IsNullOrWhiteSpace(_options.SqlServerConnectionString))
      {
        throw new InvalidOperationException(
          "SQL Server connection string not found. Set Database:SqlServerConnectionString or Database:ConnectionString.");
      }

      return new SqlConnection(_options.SqlServerConnectionString);
    }

    public IDbConnection CreatePostgresConnection()
    {
      if (string.IsNullOrWhiteSpace(_options.PostgresConnectionString))
      {
        throw new InvalidOperationException(
          "Postgres connection string not found. Set Database:PostgresConnectionString.");
      }

      return new NpgsqlConnection(_options.PostgresConnectionString);
    }
  }
}
