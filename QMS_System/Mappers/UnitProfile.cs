using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Unit;

namespace QMS_System.Mappers
{
    public class UnitProfile : Profile
    {
        public UnitProfile()
        {
            CreateMap<Unit, GetUnitResponse>();

            CreateMap<CreateUnitRequest, Unit>()
                .ForMember(d => d.Code, o => o.MapFrom(s => s.Code.Trim()))
                .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()))
                .ForMember(d => d.CreatedAt, o => o.MapFrom(_ => DateTimeOffset.UtcNow));

            // Chỉ map những trường được gửi lên (khác null)
            CreateMap<UpdateUnitRequest, Unit>()
                .ForMember(d => d.Code, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForAllMembers(o => o.Condition((src, dest, srcMember) => srcMember != null));
        }
    }
}
