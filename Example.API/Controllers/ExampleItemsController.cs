using Example.Contracts.Request;
using Example.Contracts.Response;
using Example.Implementation.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Example.API.Controllers
{
  [Route("example-items")]
  [ApiExplorerSettings(GroupName = "example-items")]
  public class ExampleItemsController : Controller
  {
    private readonly IExampleItemService exampleItemService;

    public ExampleItemsController(IExampleItemService exampleItemService)
    {
      this.exampleItemService = exampleItemService;
    }

    [HttpGet("{id:int}")]
    public GetExampleItemResponse GetExampleItem([FromRoute] GetExampleItemRequest request)
    {
      return exampleItemService.GetExampleItem(request);
    }

    [HttpPost("")]
    public CreateExampleItemResponse CreateExampleItem([FromBody] CreateExampleItemRequest request)
    {
      return exampleItemService.CreateExampleItem(request);
    }
  }
}
