namespace QMS_System.ViewModels.Notification
{
    public class NotificationDetailResponse : NotificationListItemResponse
    {
        public string Body { get; set; } = default!;
        public DateTimeOffset SendAtLocal { get; set; }
        public List<NotificationAttachmentResponse> Attachments { get; set; } = new();
    }
}
