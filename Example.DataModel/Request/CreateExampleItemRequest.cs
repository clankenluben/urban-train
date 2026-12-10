namespace Example.DataModel.Request
{
  public class CreateExampleItemRequest
  {
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
  }
}
