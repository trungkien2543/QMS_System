namespace QMS_System.ViewModels.Notification
{
    public class NotificationInfoValidateResponse
    {
        public DateTimeOffset SendAt { get; set; }
        public DateTimeOffset SendAtLocal { get; set; }
        public string TimeZoneId { get; set; } = default!;
    }
}
