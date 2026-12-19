using QMS_System.Models;

namespace QMS_System.ViewModels.News
{
    public class NewsFilter
    {
        public string? Keyword { get; set; }
        public NewsStatus? Status { get; set; }
        public int? PostedByAccountId { get; set; }
        public DateTimeOffset? From { get; set; }
        public DateTimeOffset? To { get; set; }
    }
}
