using QMS_System.ViewModels.Notification;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface INotificationSvc
    {
        NotificationInfoValidateResponse ValidateInfo(NotificationInfoValidateRequest request);
        Task<PagedResponse<NotificationCandidateResponse>> GetCandidatesAsync(string unitCode, PagingRequest paging, NotificationCandidateFilter filter);
        Task<NotificationPreviewResponse> PreviewAsync(string unitCode, NotificationPreviewRequest request);
        Task<NotificationCreateResponse> CreateAsync(string unitCode, int accountId, NotificationCreateRequest request);

        Task<PagedResponse<NotificationListItemResponse>> GetListAsync(string unitCode, PagingRequest paging, NotificationFilter filter);
        Task<NotificationDetailResponse> GetByIdAsync(string unitCode, long id);
        Task<PagedResponse<NotificationRecipientResponse>> GetRecipientsAsync(string unitCode, long id, PagingRequest paging, NotificationRecipientFilter filter);
        Task<NotificationRetryResponse> RetryAsync(string unitCode, long id, NotificationRetryRequest request);

        Task<PagedResponse<NotificationAppResponse>> GetMyListAsync(int customerId, PagingRequest paging, NotificationAppFilter filter);
        Task<NotificationAppDetailResponse> GetMyByIdAsync(int customerId, long id);
        Task<NotificationUnreadCountResponse> GetMyUnreadCountAsync(int customerId);
        Task<NotificationAppResponse> MarkReadAsync(int customerId, long id);
        Task<NotificationReadAllResponse> MarkAllReadAsync(int customerId);
    }
}
