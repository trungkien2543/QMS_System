namespace QMS_System.ViewModels.Notification
{
    public class NotificationCreateResponse
    {
        public long Id { get; set; }
        public int ReceiverCount { get; set; }
        public int SkippedCount { get; set; }
        public DateTimeOffset SendAt { get; set; }
        public DateTimeOffset SendAtLocal { get; set; }
        public string TimeZoneId { get; set; } = default!;
    }
}
