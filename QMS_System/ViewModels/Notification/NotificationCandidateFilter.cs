using QMS_System.Models;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationCandidateFilter
    {
        // Tìm theo mã, tên, email
        public string? Keyword { get; set; }

        public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;
    }
}
