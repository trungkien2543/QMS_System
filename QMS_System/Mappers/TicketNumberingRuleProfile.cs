using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.TicketNumberRule;

namespace QMS_System.Mappers
{
    // Chỉ map chiều đọc (model sang response); chiều ghi map tay trong service
    public class TicketNumberingRuleProfile : Profile
    {
        public TicketNumberingRuleProfile()
        {
            CreateMap<TicketNumberingRule, TicketNumberingRuleResponse>()
                .ForMember(d => d.ServiceName,
                    o => o.MapFrom(s => s.Service != null ? s.Service.Name : null));
        }
    }
}
