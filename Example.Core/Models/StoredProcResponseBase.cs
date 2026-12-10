namespace Example.Core.Models
{
  public class StoredProcResponseBase
  {
    public string? Data { get; set; }
    public int TotalEntities { get; set; }
    public int? StatusCode { get; set; }
    public string? ResultCode { get; set; }
  }
}
