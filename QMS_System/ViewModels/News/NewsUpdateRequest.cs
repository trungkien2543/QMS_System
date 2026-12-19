namespace QMS_System.ViewModels.News
{
    public class NewsUpdateRequest : NewsCreateRequest
    {
        // Id các tệp cũ cần xóa; tệp mới gửi qua Files
        public List<long>? RemoveAttachmentIds { get; set; }
    }
}
