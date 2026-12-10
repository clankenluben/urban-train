using AutoMapper;
using Example.Contracts.Request;
using Example.Contracts.Response;
using Example.Core.Attributes;
using Example.Implementation.Interfaces;
using Example.Repository.Interfaces;

namespace Example.Implementation.Services
{
  public class ExampleItemService : IExampleItemService
  {
    private readonly IMapper mapper;
    private readonly IExampleItemRepository exampleItemRepository;

    public ExampleItemService(IMapper mapper, IExampleItemRepository exampleItemRepository)
    {
      this.mapper = mapper;
      this.exampleItemRepository = exampleItemRepository;
    }

    [UnitOfWork]
    public CreateExampleItemResponse CreateExampleItem(CreateExampleItemRequest request)
    {
      return mapper.Map<CreateExampleItemResponse>(
        exampleItemRepository.CreateExampleItem(
          mapper.Map<DataModel.Request.CreateExampleItemRequest>(request)));
    }

    [UnitOfWork]
    public GetExampleItemResponse GetExampleItem(GetExampleItemRequest request)
    {
      return mapper.Map<GetExampleItemResponse>(
        exampleItemRepository
          .GetExampleItem(mapper.Map<DataModel.Request.GetExampleItemRequest>(request)));
    }
  }
}
