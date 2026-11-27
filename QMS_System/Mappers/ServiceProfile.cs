using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Service;

namespace QMS_System.Mappers
{
    public class ServiceProfile : Profile
    {
        public ServiceProfile()
        {
            CreateMap<Service, ServiceListResponse>()
                .ForMember(d => d.ImageUrl, o => o.MapFrom(s =>
                    s.Image != null
                        ? $"data:image/jpeg;base64,{Convert.ToBase64String(s.Image)}"
                        : null))
                .ForMember(d => d.CounterCodes, o => o.MapFrom(s =>
                    s.Counters.Select(c => c.Code).ToList()));
        }
    }
}
