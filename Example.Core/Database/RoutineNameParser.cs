using System.Text.RegularExpressions;

namespace Example.Core.Database
{
  public static class RoutineNameParser
  {
    private static readonly Regex SqlServerBracketPattern =
      new Regex("^\\[(?<schema>[^\\]]+)\\]\\.\\[(?<routine>[^\\]]+)\\]$", RegexOptions.Compiled);

    public static bool TryParseSqlServerRoutineName(
      string storedProcedureName,
      out string schemaName,
      out string routineName)
    {
      schemaName = string.Empty;
      routineName = string.Empty;

      if (string.IsNullOrWhiteSpace(storedProcedureName))
      {
        return false;
      }

      var match = SqlServerBracketPattern.Match(storedProcedureName.Trim());
      if (!match.Success)
      {
        return false;
      }

      schemaName = match.Groups["schema"].Value;
      routineName = match.Groups["routine"].Value;
      return true;
    }

    public static string NormalizeKey(string schemaName, string routineName)
    {
      return $"{schemaName}.{routineName}";
    }
  }
}
