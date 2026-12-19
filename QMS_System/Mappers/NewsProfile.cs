using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.News;

namespace QMS_System.Mappers
{
    public class NewsProfile : Profile
    {
        public NewsProfile()
        {
            // DataUrl được service điền sau, vì ProjectTo không đổi byte sang base64 được
            CreateMap<NewsAttachment, NewsAttachmentResponse>()
                .ForMember(d => d.IsImage, o => o.MapFrom(s => s.ContentType.StartsWith("image/")))
                .ForMember(d => d.DataUrl, o => o.Ignore());

            CreateMap<News, NewsListItemResponse>()
                .ForMember(d => d.PostedByName, o => o.MapFrom(s => s.PostedByAccount.FullName))
                .ForMember(d => d.UpdatedByName, o => o.MapFrom(s => s.UpdatedByAccount != null ? s.UpdatedByAccount.FullName : null))
                .ForMember(d => d.AttachmentCount, o => o.MapFrom(s => s.Attachments.Count));

            CreateMap<News, NewsDetailResponse>()
                .IncludeBase<News, NewsListItemResponse>()
                .ForMember(d => d.Attachments, o => o.MapFrom(s => s.Attachments.OrderBy(a => a.Id)));

            CreateMap<News, NewsAppResponse>();

            CreateMap<News, NewsAppDetailResponse>()
                .ForMember(d => d.Attachments, o => o.MapFrom(s => s.Attachments.OrderBy(a => a.Id)));
        }
    }
}
