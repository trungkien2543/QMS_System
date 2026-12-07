namespace QMS_System.ViewModels.CounterSession
{
    public class OpenCounterSessionResponse
    {
        public long SessionId { get; set; }
        public string CounterCode { get; set; } = default!;
        public string CounterName { get; set; } = default!;
        public DateTimeOffset StartedAt { get; set; }

        // Họ tên người bị thay thế tại quầy (null nếu quầy đang trống)
        public string? ReplacedStaffName { get; set; }
    }
}
