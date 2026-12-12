using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.FeedbackTemplate;

namespace QMS_System.Mappers
{
    public class FeedbackTemplateProfile : Profile
    {
        public FeedbackTemplateProfile()
        {
            CreateMap<FeedbackQuestionOption, FeedbackQuestionOptionResponse>();

            CreateMap<FeedbackQuestion, FeedbackQuestionResponse>()
                .ForMember(d => d.Options, o => o.MapFrom(s => s.Options.OrderBy(x => x.Order)));

            CreateMap<FeedbackTemplate, FeedbackTemplateResponse>()
                .ForMember(d => d.QuestionCount, o => o.MapFrom(s => s.Questions.Count))
                .ForMember(d => d.Questions, o => o.MapFrom(s => s.Questions.OrderBy(q => q.Order)));
        }
    }
}
