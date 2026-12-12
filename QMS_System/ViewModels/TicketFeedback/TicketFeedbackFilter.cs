namespace QMS_System.ViewModels.Feedback
{
    public class TicketFeedbackFilter
    {
        // Tìm theo STT, mã quầy hoặc tên quầy
        public string? Keyword { get; set; }

        // Lọc theo quầy dịch vụ (mã quầy)
        public string? CounterCode { get; set; }

        // Lọc theo thời gian đánh giá
        public DateTimeOffset? From { get; set; }

        public DateTimeOffset? To { get; set; }
    }
}
