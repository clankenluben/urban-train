namespace Example.Contracts.Entities
{
  public class ExampleItemDto
  {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedUtc { get; set; }
  }
}
