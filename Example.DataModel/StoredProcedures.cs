using Example.Core.Attributes;
using Example.Core.Models;

namespace Example.DataModel
{
  public static class StoredProcedures
  {
    public static class ExampleItems
    {
      [StoredProcedureOperation(StoredProcedureOperationType.Write)]
      public static string CreateExampleItemSP => "[Example].[CreateExampleItem]";

      [StoredProcedureOperation(StoredProcedureOperationType.Read)]
      public static string GetExampleItemSP => "[Example].[GetExampleItem]";
    }
  }
}
