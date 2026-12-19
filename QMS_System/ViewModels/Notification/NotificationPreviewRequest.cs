namespace QMS_System.ViewModels.Notification
{
    public class NotificationPreviewRequest : NotificationInfoRequest
    {
        public List<int> CustomerIds { get; set; } = new();
    }
}
