namespace Example.DataModel.Entities
{
  public class ExampleItem
  {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedUtc { get; set; }
  }
}
