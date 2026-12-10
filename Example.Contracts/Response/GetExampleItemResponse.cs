using Example.Contracts.Entities;

namespace Example.Contracts.Response
{
  public class GetExampleItemResponse : ResponseBase
  {
    public ExampleItemDto? ExampleItem { get; set; }
  }
}
