using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Feedback;

namespace QMS_System.Mappers
{
    public class TicketFeedbackProfile : Profile
    {
        public TicketFeedbackProfile()
        {
            CreateMap<FeedbackAnswer, FeedbackAnswerResponse>();

            // Content được ghép trong service sau khi lấy dữ liệu
            CreateMap<TicketFeedback, TicketFeedbackResponse>()
                .ForMember(d => d.CounterName, o => o.MapFrom(s => s.Counter.Name))
                .ForMember(d => d.Answers, o => o.MapFrom(s => s.Answers.OrderBy(a => a.Order)))
                .ForMember(d => d.Content, o => o.Ignore());
        }
    }
}
