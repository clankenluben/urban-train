using AutoMapper;
using Example.Core.Models;

namespace Example.Implementation.Profiles
{
  public class ExampleItemProfile : Profile
  {
    public ExampleItemProfile()
    {
      CreateMap<DataModel.Entities.ExampleItem, Contracts.Entities.ExampleItemDto>();

      CreateMap<Contracts.Request.CreateExampleItemRequest, DataModel.Request.CreateExampleItemRequest>();
      CreateMap<Contracts.Request.GetExampleItemRequest, DataModel.Request.GetExampleItemRequest>();

      CreateMap<StoredProcResponse<DataModel.Entities.ExampleItem>, Contracts.Response.CreateExampleItemResponse>()
        .ForMember(dest => dest.ExampleItem, opt => opt.MapFrom(src => src.Data));

      CreateMap<StoredProcResponse<DataModel.Entities.ExampleItem>, Contracts.Response.GetExampleItemResponse>()
        .ForMember(dest => dest.ExampleItem, opt => opt.MapFrom(src => src.Data));
    }
  }
}
