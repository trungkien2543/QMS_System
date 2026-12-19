namespace QMS_System.ViewModels.Notification
{
    public class NotificationCreateRequest : NotificationPreviewRequest
    {
        public List<IFormFile>? Files { get; set; }
    }
}
