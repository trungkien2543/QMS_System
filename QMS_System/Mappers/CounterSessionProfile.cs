using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.CounterSession;

namespace QMS_System.Mappers
{
    public class CounterSessionProfile : Profile
    {
        public CounterSessionProfile()
        {
            CreateMap<Counter, MyCounterResponse>()
                .ForMember(d => d.AccessState, o => o.Ignore())
                .ForMember(d => d.IsCurrentSession, o => o.Ignore())
                .ForMember(d => d.CurrentStaffName, o => o.MapFrom(s =>
                    s.Sessions
                        .Where(x => x.EndedAt == null)
                        .Select(x => x.Account.FullName)
                        .FirstOrDefault()));

            CreateMap<CounterSession, OpenCounterSessionResponse>()
                .ForMember(d => d.SessionId, o => o.MapFrom(s => s.Id))
                .ForMember(d => d.CounterName, o => o.MapFrom(s => s.Counter.Name))
                .ForMember(d => d.ReplacedStaffName, o => o.Ignore());
        }
    }
}
