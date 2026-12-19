namespace QMS_System.ViewModels.Notification
{
    public class NotificationRetryRequest
    {
        // Bỏ trống = thử lại tất cả người nhận thất bại
        public List<long>? RecipientIds { get; set; }
    }
}
