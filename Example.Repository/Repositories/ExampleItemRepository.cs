using Example.Core.Context;
using Example.Core.Models;
using Example.DataModel;
using Example.DataModel.Entities;
using Example.DataModel.Request;
using Example.Repository.Interfaces;

namespace Example.Repository.Repositories
{
  public class ExampleItemRepository : IExampleItemRepository
  {
    public StoredProcResponse<ExampleItem> CreateExampleItem(CreateExampleItemRequest request)
    {
      return UnitOfWorkContext.Current
        .Query<ExampleItem>(StoredProcedures.ExampleItems.CreateExampleItemSP, request);
    }

    public StoredProcResponse<ExampleItem> GetExampleItem(GetExampleItemRequest request)
    {
      return UnitOfWorkContext.Current
        .Query<ExampleItem>(StoredProcedures.ExampleItems.GetExampleItemSP, request);
    }
  }
}
