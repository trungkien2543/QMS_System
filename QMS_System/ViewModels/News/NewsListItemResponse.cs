using QMS_System.Models;

namespace QMS_System.ViewModels.News
{
    public class NewsListItemResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = default!;
        public NewsStatus Status { get; set; }
        public int PostedByAccountId { get; set; }
        public string PostedByName { get; set; } = default!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? PublishedAt { get; set; }
        public DateTimeOffset? ExpiredAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
        public string? UpdatedByName { get; set; }
        public int AttachmentCount { get; set; }
    }
}
