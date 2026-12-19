namespace QMS_System.ViewModels.News
{
    public class NewsAppResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = default!;
        public DateTimeOffset? PublishedAt { get; set; }
        public DateTimeOffset? ExpiredAt { get; set; }
    }
}
