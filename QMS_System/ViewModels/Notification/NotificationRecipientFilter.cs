using QMS_System.Models;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationRecipientFilter
    {
        public string? Keyword { get; set; }
        public NotificationRecipientStatus? Status { get; set; }
    }

}
