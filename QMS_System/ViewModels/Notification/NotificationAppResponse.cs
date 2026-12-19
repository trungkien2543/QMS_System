namespace QMS_System.ViewModels.Notification
{
    public class NotificationAppResponse
    {
        // Id của dòng người nhận, dùng để đánh dấu đã đọc
        public long Id { get; set; }
        public long NotificationId { get; set; }
        public string Title { get; set; } = default!;
        public string Body { get; set; } = default!;
        public DateTimeOffset? SentAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }
        public bool IsRead { get; set; }
        public int AttachmentCount { get; set; }
    }
}
