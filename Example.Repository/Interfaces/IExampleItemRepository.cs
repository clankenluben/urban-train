using Example.Core.Models;
using Example.DataModel.Entities;
using Example.DataModel.Request;

namespace Example.Repository.Interfaces
{
  public interface IExampleItemRepository
  {
    StoredProcResponse<ExampleItem> CreateExampleItem(CreateExampleItemRequest request);
    StoredProcResponse<ExampleItem> GetExampleItem(GetExampleItemRequest request);
  }
}
