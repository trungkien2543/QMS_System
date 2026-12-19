namespace QMS_System.ViewModels.Notification
{
    public class NotificationAppDetailResponse : NotificationAppResponse
    {
        public List<NotificationAttachmentResponse> Attachments { get; set; } = new();
    }
}
