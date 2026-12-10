namespace Example.Core.Models
{
  public class StoredProcResponse<T>
  {
    public ResultCode ResultCode { get; }
    public int TotalEntities { get; set; }
    public T? Data { get; }

    public bool IsSuccess => ResultCode == ResultCode.Success;

    public StoredProcResponse(ResultCode statusCode, T? data)
    {
      ResultCode = statusCode;
      Data = data;
    }
  }
}
