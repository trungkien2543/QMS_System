using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.TransferTicket;

namespace QMS_System.Mappers
{
    public class TicketTransferProfile : Profile
    {
        public TicketTransferProfile()
        {
            CreateMap<TicketTransfer, TicketTransferResponse>()
                .ForMember(d => d.TicketNumber, o => o.MapFrom(s => s.Ticket.Number))
                .ForMember(d => d.ServiceCode, o => o.MapFrom(s => s.Ticket.ServiceCode))
                .ForMember(d => d.ServiceName, o => o.MapFrom(s => s.Ticket.Service.Name))
                .ForMember(d => d.FromCounterName, o => o.MapFrom(s => s.FromCounter.Name))
                .ForMember(d => d.ToCounterName, o => o.MapFrom(s => s.ToCounter.Name));
        }
    }
}
