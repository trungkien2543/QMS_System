using AutoMapper;
using QMS_System.Constants;
using QMS_System.Models;
using QMS_System.ViewModels.Notification;

namespace QMS_System.Mappers
{
    public class NotificationProfile : Profile
    {
        public NotificationProfile()
        {
            // DataUrl được service điền sau, vì ProjectTo không đổi byte sang base64 được
            CreateMap<NotificationAttachment, NotificationAttachmentResponse>()
                .ForMember(d => d.IsImage, o => o.MapFrom(s => s.ContentType.StartsWith("image/")))
                .ForMember(d => d.DataUrl, o => o.Ignore());

            CreateMap<Customer, NotificationCandidateResponse>()
                .ForMember(d => d.CustomerId, o => o.MapFrom(s => s.Id))
                .ForMember(d => d.AccountActive, o => o.MapFrom(s => (int)s.Status == NotificationRules.CustomerActiveStatus))
                .ForMember(d => d.IsValid, o => o.Ignore())
                .ForMember(d => d.InvalidReason, o => o.Ignore());

            CreateMap<Notification, NotificationListItemResponse>()
                .ForMember(d => d.CreatedByName, o => o.MapFrom(s => s.CreatedByAccount != null ? s.CreatedByAccount.FullName : null))
                .ForMember(d => d.TotalRecipients, o => o.MapFrom(s => s.Recipients.Count))
                .ForMember(d => d.PendingCount, o => o.MapFrom(s => s.Recipients.Count(r => r.Status == NotificationRecipientStatus.Pending)))
                .ForMember(d => d.SuccessCount, o => o.MapFrom(s => s.Recipients.Count(r => r.Status == NotificationRecipientStatus.Success)))
                .ForMember(d => d.FailedCount, o => o.MapFrom(s => s.Recipients.Count(r => r.Status == NotificationRecipientStatus.Failed)))
                .ForMember(d => d.AttachmentCount, o => o.MapFrom(s => s.Attachments.Count));

            CreateMap<Notification, NotificationDetailResponse>()
                .IncludeBase<Notification, NotificationListItemResponse>()
                .ForMember(d => d.SendAtLocal, o => o.Ignore())
                .ForMember(d => d.Attachments, o => o.MapFrom(s => s.Attachments.OrderBy(a => a.Id)));

            CreateMap<NotificationRecipient, NotificationRecipientResponse>()
                .ForMember(d => d.CustomerName, o => o.MapFrom(s => s.Customer.Name))
                .ForMember(d => d.CustomerEmail, o => o.MapFrom(s => s.Customer.Email));

            CreateMap<NotificationRecipient, NotificationAppResponse>()
                .ForMember(d => d.Title, o => o.MapFrom(s => s.Notification.Title))
                .ForMember(d => d.Body, o => o.MapFrom(s => s.Notification.Body))
                .ForMember(d => d.IsRead, o => o.MapFrom(s => s.ReadAt != null))
                .ForMember(d => d.AttachmentCount, o => o.MapFrom(s => s.Notification.Attachments.Count));

            CreateMap<NotificationRecipient, NotificationAppDetailResponse>()
                .IncludeBase<NotificationRecipient, NotificationAppResponse>()
                .ForMember(d => d.Attachments, o => o.MapFrom(s => s.Notification.Attachments.OrderBy(a => a.Id)));
        }
    }
}
