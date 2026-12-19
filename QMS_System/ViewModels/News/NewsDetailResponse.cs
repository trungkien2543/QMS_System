namespace QMS_System.ViewModels.News
{
    public class NewsDetailResponse : NewsListItemResponse
    {
        public string Content { get; set; } = default!;
        public List<NewsAttachmentResponse> Attachments { get; set; } = new();
    }
}
