namespace QMS_System.ViewModels.News
{
    public class NewsAppDetailResponse : NewsAppResponse
    {
        public string Content { get; set; } = default!;
        public List<NewsAttachmentResponse> Attachments { get; set; } = new();
    }
}
