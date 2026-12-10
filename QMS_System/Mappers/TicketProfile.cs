using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Ticket;

namespace QMS_System.Mappers
{
    public class TicketProfile : Profile
    {
        public TicketProfile()
        {
            // Lần xử lý gần nhất của phiếu
            CreateMap<Ticket, TicketResponse>()
                .ForMember(d => d.ServiceName, o => o.MapFrom(s => s.Service.Name))
                .ForMember(d => d.StartedAt, o => o.MapFrom(s =>
                    s.TicketHandlings.OrderByDescending(h => h.Id)
                        .Select(h => h.StartedAt).FirstOrDefault()))
                .ForMember(d => d.StaffName, o => o.MapFrom(s =>
                    s.TicketHandlings.OrderByDescending(h => h.Id)
                        .Select(h => h.CounterSession != null
                            ? h.CounterSession.Account.FullName : null)
                        .FirstOrDefault()))
                .ForMember(d => d.CounterCode, o => o.MapFrom(s =>
                    s.TicketHandlings.OrderByDescending(h => h.Id)
                        .Select(h => h.CounterCode).FirstOrDefault()))
                .ForMember(d => d.CounterName, o => o.MapFrom(s =>
                    s.TicketHandlings.OrderByDescending(h => h.Id)
                        .Select(h => h.Counter.Name).FirstOrDefault()))
                .ForMember(d => d.CustomerName, o => o.MapFrom(s =>
                    s.Booking != null ? s.Booking.Customer.Name : null));

            CreateMap<TicketHandling, CallTicketResponse>()
                        .ForMember(d => d.HandlingId, o => o.MapFrom(s => s.Id))
                        .ForMember(d => d.TicketNumber, o => o.MapFrom(s => s.Ticket.Number))
                        .ForMember(d => d.CounterName, o => o.MapFrom(s => s.Counter.Name))
                        .ForMember(d => d.SoundUrl, o => o.Ignore());

            CreateMap<TicketHandling, TicketFinishResponse>()
                        .ForMember(d => d.HandlingId, o => o.MapFrom(s => s.Id))
                        .ForMember(d => d.HandlingStatus, o => o.MapFrom(s => s.Status))
                        .ForMember(d => d.TicketNumber, o => o.MapFrom(s => s.Ticket.Number))
                        .ForMember(d => d.TicketStatus, o => o.MapFrom(s => s.Ticket.Status));

            CreateMap<Ticket, SetTicketPriorityResponse>()
                    .ForMember(d => d.TicketId, o => o.MapFrom(s => s.Id))
                    .ForMember(d => d.TicketNumber, o => o.MapFrom(s => s.Number));
        }
    }
}
