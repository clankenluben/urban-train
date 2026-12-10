using Example.Core.Attributes;
using Example.Core.Database;
using Example.Core.Interfaces;
using Example.Core.Models;
using Example.DataModel;
using System.Reflection;

namespace Example.Repository.Infrastructure
{
  public sealed class StoredProcedureMetadataProvider : IStoredProcedureMetadataProvider
  {
    private readonly IReadOnlyDictionary<string, StoredProcedureMetadata> metadataByStoredProcedureName;
    private readonly IReadOnlyCollection<StoredProcedureMetadata> allMetadata;

    public StoredProcedureMetadataProvider()
    {
      var discoveredMetadata = new Dictionary<string, StoredProcedureMetadata>(StringComparer.OrdinalIgnoreCase);
      var missingAttributes = new List<string>();

      var nestedTypes = typeof(StoredProcedures)
        .GetNestedTypes(BindingFlags.Public)
        .OrderBy(type => type.Name, StringComparer.Ordinal)
        .ToList();

      foreach (var nestedType in nestedTypes)
      {
        var properties = nestedType
          .GetProperties(BindingFlags.Public | BindingFlags.Static)
          .Where(property => property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0)
          .OrderBy(property => property.Name, StringComparer.Ordinal)
          .ToList();

        foreach (var property in properties)
        {
          var operationAttribute = property.GetCustomAttribute<StoredProcedureOperationAttribute>();
          if (operationAttribute is null)
          {
            missingAttributes.Add($"{nestedType.Name}.{property.Name}");
            continue;
          }

          var storedProcedureName = property.GetValue(null)?.ToString();
          if (string.IsNullOrWhiteSpace(storedProcedureName))
          {
            throw new InvalidOperationException(
              $"Stored procedure constant value is empty for '{nestedType.Name}.{property.Name}'.");
          }

          if (!RoutineNameParser.TryParseSqlServerRoutineName(storedProcedureName, out var schemaName, out var routineName))
          {
            throw new InvalidOperationException(
              $"Stored procedure name '{storedProcedureName}' on '{nestedType.Name}.{property.Name}' is not in expected format '[Schema].[Routine]'.");
          }

          var metadata = new StoredProcedureMetadata(
            storedProcedureName,
            schemaName,
            routineName,
            MapOperationKind(operationAttribute.OperationType));

          if (discoveredMetadata.ContainsKey(storedProcedureName))
          {
            throw new InvalidOperationException(
              $"Duplicate stored procedure constant detected for '{storedProcedureName}'.");
          }

          discoveredMetadata[storedProcedureName] = metadata;
        }
      }

      if (missingAttributes.Count > 0)
      {
        throw new InvalidOperationException(
          $"StoredProcedureOperationAttribute is missing on: {string.Join(", ", missingAttributes)}");
      }

      metadataByStoredProcedureName = discoveredMetadata;
      allMetadata = discoveredMetadata.Values.ToList();
    }

    public StoredProcedureMetadata GetByStoredProcedureName(string storedProcedureName)
    {
      if (metadataByStoredProcedureName.TryGetValue(storedProcedureName, out var metadata))
      {
        return metadata;
      }

      throw new InvalidOperationException(
        $"No stored procedure metadata registered for '{storedProcedureName}'.");
    }

    public IReadOnlyCollection<StoredProcedureMetadata> GetAll()
    {
      return allMetadata;
    }

    private static StoredProcedureOperationKind MapOperationKind(StoredProcedureOperationType operationType)
    {
      return operationType switch
      {
        StoredProcedureOperationType.Read => StoredProcedureOperationKind.Read,
        StoredProcedureOperationType.Write => StoredProcedureOperationKind.Write,
        _ => throw new ArgumentOutOfRangeException(nameof(operationType), operationType, "Unsupported operation type.")
      };
    }
  }
}
