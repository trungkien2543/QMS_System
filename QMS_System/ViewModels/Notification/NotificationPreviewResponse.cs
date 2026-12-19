namespace QMS_System.ViewModels.Notification
{
    public class NotificationPreviewResponse
    {
        public int ValidCount { get; set; }
        public int InvalidCount { get; set; }
        public bool CanSend { get; set; }
        public DateTimeOffset SendAt { get; set; }
        public DateTimeOffset SendAtLocal { get; set; }
        public string TimeZoneId { get; set; } = default!;
        public List<NotificationInvalidRecipientResponse> InvalidRecipients { get; set; } = new();
    }
}
