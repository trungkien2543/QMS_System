namespace QMS_System.ViewModels.News
{
    public class NewsAttachmentFileResponse
    {
        public string FileName { get; set; } = default!;
        public string ContentType { get; set; } = default!;
        public byte[] Data { get; set; } = default!;
    }
}
