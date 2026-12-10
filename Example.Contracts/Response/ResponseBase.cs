using Example.Core.Models;

namespace Example.Contracts.Response
{
  public class ResponseBase
  {
    public ResultCode ResultCode { get; set; }
    public int TotalEntities { get; set; }
  }
}
