namespace QMS_System.ViewModels.Notification
{
    public class NotificationInfoValidateRequest : NotificationInfoRequest
    {
        // Thông tin tệp FE định đính kèm (kiểm tra định dạng và dung lượng, chưa cần upload)
        public List<NotificationFileInfoRequest>? FileInfos { get; set; }
    }
}
