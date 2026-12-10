namespace Example.Core.Context
{
  public static class StoredProcedureHelper
  {
    public static bool RequiresUserId(string storedProcedureName)
    {
      // Adjust this scanning logic as needed if you split StoredProcedures into multiple classes or assemblies.
      //var spDefiningTypes = new[] { typeof(StoredProcedures) };

      //foreach (var type in spDefiningTypes.SelectMany(t => t.GetNestedTypes(BindingFlags.Public)))
      //{
      //  var field = type.GetFields(BindingFlags.Public | BindingFlags.Static)
      //                  .FirstOrDefault(f => f.GetValue(null)?.ToString() == storedProcedureName);
      //  if (field != null)
      //  {
      //    return field.IsDefined(typeof(RequiresUserIdAttribute), false);
      //  }
      //}
      return false;
    }
  }
}
