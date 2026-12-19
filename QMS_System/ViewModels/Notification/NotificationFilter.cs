using QMS_System.Models;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationFilter
    {
        public string? Keyword { get; set; }
        public NotificationChannel? Channel { get; set; }
        public NotificationSendMode? SendMode { get; set; }
        public DateTimeOffset? From { get; set; }
        public DateTimeOffset? To { get; set; }
    }
}
