namespace QMS_System.ViewModels.Feedback
{
    public class TicketFeedbackLookupResponse
    {
        public string TicketNumber { get; set; } = default!;
        public DateTimeOffset ServiceDate { get; set; }

        // Quầy xử lý STT; null nếu STT chưa có ai xử lý
        public string? CounterCode { get; set; }
        public string? CounterName { get; set; }

        // true: hiện người xử lý và ảnh; false: ẩn
        public bool HasHandler { get; set; }
        public string? HandlerName { get; set; }

        // data:image/jpeg;base64,... (null nếu nhân viên chưa có ảnh)
        public string? HandlerAvatarUrl { get; set; }
    }
}
