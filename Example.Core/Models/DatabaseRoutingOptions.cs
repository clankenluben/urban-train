using Microsoft.Extensions.Configuration;

namespace Example.Core.Models
{
  public sealed class DatabaseRoutingOptions
  {
    public string SqlServerConnectionString { get; init; } = string.Empty;
    public string? PostgresConnectionString { get; init; }
    public DatabaseProvider ReadSource { get; init; } = DatabaseProvider.SqlServer;
    public DatabaseProvider WritePrimary { get; init; } = DatabaseProvider.SqlServer;
    public bool EnableDualWrite { get; init; } = true;
    public SecondaryWriteFailureMode SecondaryWriteFailureMode { get; init; } = SecondaryWriteFailureMode.LogOnly;
    public bool ValidatePostgresMappingsOnStartup { get; init; } = true;

    public bool RequiresPostgresConnection =>
      ReadSource == DatabaseProvider.Postgres
      || WritePrimary == DatabaseProvider.Postgres
      || EnableDualWrite;

    public bool RequiresSqlServerConnection =>
      ReadSource == DatabaseProvider.SqlServer
      || WritePrimary == DatabaseProvider.SqlServer
      || EnableDualWrite;

    public static DatabaseRoutingOptions FromConfiguration(IConfiguration configuration)
    {
      var sqlServerConnectionString =
        configuration["Database:SqlServerConnectionString"]
        ?? configuration["Database:ConnectionString"]
        ?? string.Empty;

      var postgresConnectionString = configuration["Database:PostgresConnectionString"];

      return new DatabaseRoutingOptions
      {
        SqlServerConnectionString = sqlServerConnectionString,
        PostgresConnectionString = postgresConnectionString,
        ReadSource = ParseEnum(configuration["DatabaseRouting:ReadSource"], DatabaseProvider.SqlServer),
        WritePrimary = ParseEnum(configuration["DatabaseRouting:WritePrimary"], DatabaseProvider.SqlServer),
        EnableDualWrite = ParseBool(configuration["DatabaseRouting:EnableDualWrite"], defaultValue: true),
        SecondaryWriteFailureMode = ParseEnum(
          configuration["DatabaseRouting:SecondaryWriteFailureMode"],
          SecondaryWriteFailureMode.LogOnly),
        ValidatePostgresMappingsOnStartup = ParseBool(
          configuration["DatabaseRouting:ValidatePostgresMappingsOnStartup"],
          defaultValue: true)
      };
    }

    private static TEnum ParseEnum<TEnum>(string? rawValue, TEnum defaultValue) where TEnum : struct
    {
      if (string.IsNullOrWhiteSpace(rawValue))
      {
        return defaultValue;
      }

      return Enum.TryParse<TEnum>(rawValue, ignoreCase: true, out var parsed)
        ? parsed
        : defaultValue;
    }

    private static bool ParseBool(string? rawValue, bool defaultValue)
    {
      if (string.IsNullOrWhiteSpace(rawValue))
      {
        return defaultValue;
      }

      return bool.TryParse(rawValue, out var parsed)
        ? parsed
        : defaultValue;
    }
  }
}
