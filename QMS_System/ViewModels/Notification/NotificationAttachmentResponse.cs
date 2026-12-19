namespace QMS_System.ViewModels.Notification
{
    public class NotificationAttachmentResponse
    {
        public long Id { get; set; }
        public string FileName { get; set; } = default!;
        public string ContentType { get; set; } = default!;
        public int Size { get; set; }
        public bool IsImage { get; set; }
        public string DataUrl { get; set; } = default!;
    }
}
