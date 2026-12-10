using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Counter;

namespace QMS_System.Mappers
{
    public class CounterProfile : Profile
    {
        public CounterProfile()
        {
            CreateMap<Counter, CounterListResponse>();

            CreateMap<CounterCreateRequest, Counter>()
            .ForMember(dest => dest.Code,
                opt => opt.MapFrom(src => src.Code.Trim()))
            .ForMember(dest => dest.Name,
                opt => opt.MapFrom(src => src.Name.Trim()))
            .ForMember(dest => dest.Description,
                opt => opt.MapFrom(src => src.Description == null
                    ? null
                    : src.Description.Trim()))
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.Status))
            .ForMember(dest => dest.UnitCode,
                opt => opt.Ignore())
            .ForMember(dest => dest.OperatingStatus,
                opt => opt.Ignore())
            .ForMember(dest => dest.Services,
                     opt => opt.Ignore());


            // ---------------- For Detail ------------------
            CreateMap<Service, CounterServiceResponse>();
            CreateMap<Account, CounterAccountResponse>();

            CreateMap<TicketHandling, CounterTicketResponse>()
                .ForMember(d => d.HandlingId, o => o.MapFrom(s => s.Id))
                .ForMember(d => d.TicketNumber, o => o.MapFrom(s => s.Ticket.Number))
                .ForMember(d => d.ServiceCode, o => o.MapFrom(s => s.Ticket.ServiceCode))
                .ForMember(d => d.ServiceName, o => o.MapFrom(s => s.Ticket.Service.Name));

            CreateMap<Counter, CounterDetailResponse>()
                .ForMember(d => d.Accounts, o => o.MapFrom(s => s.Accounts.OrderBy(a => a.FullName)));

            CreateMap<Counter, CounterReceivingResponse>()
                .ForMember(d => d.CounterCode, o => o.MapFrom(s => s.Code))
                .ForMember(d => d.CounterName, o => o.MapFrom(s => s.Name))
                .ForMember(d => d.IsReceiving, o => o.MapFrom(s => s.OperatingStatus == CounterOperatingStatus.Processing));

        }
    }
}
