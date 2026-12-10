using Example.Contracts.Entities;

namespace Example.Contracts.Response
{
  public class CreateExampleItemResponse : ResponseBase
  {
    public ExampleItemDto? ExampleItem { get; set; }
  }
}
