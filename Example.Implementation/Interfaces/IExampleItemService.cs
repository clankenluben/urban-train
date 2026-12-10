using Example.Contracts.Request;
using Example.Contracts.Response;

namespace Example.Implementation.Interfaces
{
  public interface IExampleItemService
  {
    CreateExampleItemResponse CreateExampleItem(CreateExampleItemRequest request);
    GetExampleItemResponse GetExampleItem(GetExampleItemRequest request);
  }
}
